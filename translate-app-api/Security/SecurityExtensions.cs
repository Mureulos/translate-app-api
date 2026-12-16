using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using translate_app.Domain.Services;

namespace translate_app.Api.Security;

public static class AuthPolicies
{
    public const string Admin = "Admin";
}

public static class RateLimitPolicies
{
    public const string Auth = "auth";
    public const string Translate = "translate";
    public const string Upload = "upload";
}

public static class SecurityExtensions
{
    /// <summary>
    /// Falha na inicialização se faltar segredo ou se ele for fraco. Melhor não subir do que subir inseguro.
    /// </summary>
    public static void ValidateSecurityConfiguration(this WebApplicationBuilder builder)
    {
        var config = builder.Configuration;
        var errors = new List<string>();

        var jwtKey = config["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
            errors.Add("Jwt:Key must have at least 32 bytes (256 bits).");
        if (string.IsNullOrWhiteSpace(config["Jwt:Issuer"])) errors.Add("Jwt:Issuer is required.");
        if (string.IsNullOrWhiteSpace(config["Jwt:Audience"])) errors.Add("Jwt:Audience is required.");

        var encryptionKey = config["Encryption:Key"];
        if (string.IsNullOrWhiteSpace(encryptionKey) || encryptionKey.Length < 32)
            errors.Add("Encryption:Key must have at least 32 characters.");

        if (string.IsNullOrWhiteSpace(config.GetConnectionString("DefaultConnection")))
            errors.Add("ConnectionStrings:DefaultConnection is required.");

        if (!builder.Environment.IsDevelopment())
        {
            if (encryptionKey is not null && encryptionKey == jwtKey)
                errors.Add("Encryption:Key must be different from Jwt:Key.");
            if (string.IsNullOrWhiteSpace(config["Cors:AllowedOrigins"]))
                errors.Add("Cors:AllowedOrigins is required outside Development.");
        }

        if (errors.Count > 0)
            throw new InvalidOperationException("Insecure or missing configuration:\n - " + string.Join("\n - ", errors));
    }

    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration config, IWebHostEnvironment env)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = !env.IsDevelopment();
                options.SaveToken = false;
                options.MapInboundClaims = false; // mantém "sub", "jti", "role" com os nomes originais

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = config["Jwt:Issuer"],
                    ValidAudience = config["Jwt:Audience"],
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!)),
                    NameClaimType = JwtRegisteredClaimNames.Sub,
                    RoleClaimType = "role",
                    ClockSkew = TimeSpan.Zero
                };

                options.Events = new JwtBearerEvents
                {
                    // Token revogado no logout deixa de valer na hora
                    OnTokenValidated = async context =>
                    {
                        var jti = context.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
                        if (string.IsNullOrEmpty(jti))
                        {
                            context.Fail("Token without jti.");
                            return;
                        }

                        var revocation = context.HttpContext.RequestServices.GetRequiredService<ITokenRevocationService>();
                        if (await revocation.IsRevokedAsync(jti, context.HttpContext.RequestAborted))
                            context.Fail("Token revoked.");
                    },
                    OnAuthenticationFailed = context =>
                    {
                        SecurityLog(context.HttpContext).LogWarning(
                            "JWT rejected: {Reason}. Ip={Ip} Path={Path}",
                            context.Exception.GetType().Name,
                            context.HttpContext.Connection.RemoteIpAddress,
                            context.HttpContext.Request.Path);
                        return Task.CompletedTask;
                    },
                    OnForbidden = context =>
                    {
                        SecurityLog(context.HttpContext).LogWarning(
                            "Access denied (403). UserId={UserId} Ip={Ip} Path={Path}",
                            context.HttpContext.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value,
                            context.HttpContext.Connection.RemoteIpAddress,
                            context.HttpContext.Request.Path);
                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthPolicies.Admin, policy => policy.RequireAuthenticatedUser().RequireRole("Admin"));

        return services;
    }

    /// <summary>
    /// Limite de requisições por IP (ou por usuário logado). Protege contra força bruta no login
    /// e contra alguém gastar a cota da IA chamando a tradução sem parar.
    /// </summary>
    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services, IConfiguration config)
    {
        var section = config.GetSection("RateLimiting");

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Limite geral para toda a API
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = section.GetValue("GlobalPerMinute", 120),
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));

            // Login, cadastro e MFA: bem restrito (força bruta)
            options.AddPolicy(RateLimitPolicies.Auth, context =>
                RateLimitPartition.GetFixedWindowLimiter(ClientIp(context), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = section.GetValue("AuthPerMinute", 10),
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));

            // Tradução: cada chamada custa cota da IA
            options.AddPolicy(RateLimitPolicies.Translate, context =>
                RateLimitPartition.GetSlidingWindowLimiter(PartitionKey(context), _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = section.GetValue("TranslatePerMinute", 20),
                    Window = TimeSpan.FromMinutes(1),
                    SegmentsPerWindow = 6,
                    QueueLimit = 0
                }));

            options.AddPolicy(RateLimitPolicies.Upload, context =>
                RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = section.GetValue("UploadPerMinute", 5),
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));

            options.OnRejected = async (context, cancellationToken) =>
            {
                var http = context.HttpContext;
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    http.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();

                SecurityLog(http).LogWarning("Rate limit exceeded. Partition={Partition} Path={Path}",
                    PartitionKey(http), http.Request.Path);

                http.Response.ContentType = "application/problem+json";
                await http.Response.WriteAsJsonAsync(new
                {
                    type = "RateLimit.Exceeded",
                    title = "Too Many Requests",
                    status = 429,
                    detail = "Too many requests. Wait a moment and try again."
                }, cancellationToken);
            };
        });

        return services;
    }

    /// <summary>
    /// No Render a API fica atrás de um proxy que termina o HTTPS. Sem isto o IP de todo mundo
    /// seria o do proxy (quebrando o rate limit) e a API acharia que a conexão é HTTP.
    /// </summary>
    public static IServiceCollection AddProxyForwardedHeaders(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = config.GetValue("ForwardedHeaders:ForwardLimit", 1);
            // O IP do proxy do Render muda; confiamos no primeiro salto (ForwardLimit = 1)
            options.KnownNetworks.Clear();
            options.KnownProxies.Clear();
        });
        return services;
    }

    /// <summary>Cabeçalhos de segurança em todas as respostas (OWASP Secure Headers).</summary>
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers["X-Content-Type-Options"] = "nosniff";
                headers["X-Frame-Options"] = "DENY";
                headers["Referrer-Policy"] = "no-referrer";
                headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
                headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
                headers["Cross-Origin-Opener-Policy"] = "same-origin";
                headers.Remove("Server");
                headers.Remove("X-Powered-By");
                if (!headers.ContainsKey("Cache-Control"))
                    headers.CacheControl = "no-store";
                return Task.CompletedTask;
            });

            await next();
        });
    }

    private static string PartitionKey(HttpContext context)
    {
        var userId = context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        return userId is not null ? $"user:{userId}" : $"ip:{ClientIp(context)}";
    }

    private static string ClientIp(HttpContext context)
        => context.Connection.RemoteIpAddress?.ToString() ?? IPAddress.None.ToString();

    private static ILogger SecurityLog(HttpContext context)
        => context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Security");
}
