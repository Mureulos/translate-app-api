using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using translate_app.Api.Extensions;
using translate_app.Api.Security;
using translate_app.Application.UseCases.Auth.Login;
using translate_app.Application.UseCases.Auth.Logout;
using translate_app.Application.UseCases.Auth.Mfa;
using translate_app.Application.UseCases.Auth.Signin;
using translate_app.Domain.Entities.DTOs;

namespace translate_app.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[EnableRateLimiting(RateLimitPolicies.Auth)]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("signin")]
    public async Task<IActionResult> Signin([FromBody] UserDto dto, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new SiginCommand(dto), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>
    /// Login. Se o usuário tiver MFA ativo e o corpo não trouxer "mfaCode", a resposta vem com
    /// "mfaRequired": true e sem token; o cliente repete a chamada com o código de 6 dígitos.
    /// </summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] AuthDto dto, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new LoginCommand(dto), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Revoga o token atual: ele deixa de valer mesmo antes de expirar.</summary>
    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var command = new LogoutCommand(userId.Value, User.GetTokenId(), User.GetTokenExpiration());
        var result = await _mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Gera a chave do app autenticador (Google Authenticator, Authy...). Ainda não liga o MFA.</summary>
    [Authorize]
    [HttpPost("mfa/setup")]
    public async Task<IActionResult> SetupMfa(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        return this.ToActionResult(await _mediator.Send(new SetupMfaCommand(userId.Value), cancellationToken));
    }

    /// <summary>Confirma o primeiro código gerado pelo app e liga o MFA.</summary>
    [Authorize]
    [HttpPost("mfa/enable")]
    public async Task<IActionResult> EnableMfa([FromBody] MfaCodeDto dto, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        return this.ToActionResult(await _mediator.Send(new EnableMfaCommand(userId.Value, dto.Code), cancellationToken));
    }

    [Authorize]
    [HttpPost("mfa/disable")]
    public async Task<IActionResult> DisableMfa([FromBody] DisableMfaDto dto, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        return this.ToActionResult(await _mediator.Send(
            new DisableMfaCommand(userId.Value, dto.Password, dto.Code), cancellationToken));
    }
}
