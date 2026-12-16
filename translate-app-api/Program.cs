using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using DotNetEnv;
using translate_app.Api.Security;
using translate_app.application;
using translate_app.Domain.Services;
using translate_app.Infrastructure.Services;
using translate_app.Infrastructure;
using translate_app.Infrastructure.Data;

// Lê o .env local (procurando nas pastas acima também). Em produção as variáveis vêm do Render.
Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true)
    .AddEnvironmentVariables();

// Logs estruturados em JSON fora do ambiente local (fácil de filtrar no painel do Render)
if (!builder.Environment.IsDevelopment())
{
    builder.Logging.ClearProviders();
    builder.Logging.AddJsonConsole(options =>
    {
        options.IncludeScopes = true;
        options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ ";
        options.UseUtcTimestamp = true;
    });
}

builder.ValidateSecurityConfiguration();

builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    options.Limits.MaxRequestBodySize = 6 * 1024 * 1024; // 6 MB (upload de arquivo é o maior caso)
});

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();

builder.Services.AddJwtAuthentication(builder.Configuration, builder.Environment);
builder.Services.AddApiRateLimiting(builder.Configuration);
builder.Services.AddProxyForwardedHeaders(builder.Configuration);

builder.Services.AddProblemDetails();
builder.Services.AddControllers();

builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = true;
});

builder.Services.AddScoped<IUploadFile, UploadFile>();
builder.Services.AddSingleton<IOcrService, OcrService>();

// Cors:AllowedOrigins = comma-separated list (e.g. "https://meu-app.netlify.app,http://localhost:4200")
var allowedOrigins = (builder.Configuration["Cors:AllowedOrigins"] ?? "http://localhost:4200")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    .Select(origin => origin.TrimEnd('/'))
    .ToArray();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp",
        policy =>
        {
            policy.WithOrigins(allowedOrigins)
                  .WithHeaders("Authorization", "Content-Type", "Accept")
                  .WithMethods("GET", "POST", "PUT", "DELETE")
                  .SetPreflightMaxAge(TimeSpan.FromHours(1));
        });
});

builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database", tags: ["ready"])
    .AddCheck<RedisHealthCheck>("redis", tags: ["ready"]);

var app = builder.Build();

// Migrations automáticas no start (padrão). Para controlar na mão (rollback, janela de manutenção),
// defina Database__MigrateOnStartup=false e rode o script SQL descrito em docs/MIGRATIONS-E-ROLLBACK.md
if (app.Configuration.GetValue("Database:MigrateOnStartup", true))
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.Migrate();

    if (!dbContext.Languages.Any())
    {
        var sqlFile = Path.Combine(app.Environment.ContentRootPath, "init-db", "init-languages.sql");
        if (File.Exists(sqlFile))
        {
            var sql = File.ReadAllText(sqlFile);
            dbContext.Database.ExecuteSqlRaw(sql);
        }
    }
}

app.UseForwardedHeaders();

// Erro inesperado: resposta genérica (ProblemDetails), sem stack trace para o cliente
app.UseExceptionHandler();
app.UseStatusCodePages();

if (!app.Environment.IsDevelopment())
    app.UseHsts();

// O health check do Render chama a porta interna em HTTP, então ele não é redirecionado
app.UseWhen(context => !context.Request.Path.StartsWithSegments("/health"),
    branch => branch.UseHttpsRedirection());

app.UseSecurityHeaders();

app.UseCors("AllowAngularApp");

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

// /health = a API está de pé (usado pelo Render). /health/ready = banco e Redis respondem (monitoramento).
app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false }).DisableRateLimiting();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

app.MapControllers();
app.Run();
