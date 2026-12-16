using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using translate_app.Api.Extensions;
using translate_app.Api.Security;
using translate_app.Application.UseCases.User.DeleteUser;
using translate_app.Application.UseCases.User.GetAllUsers;
using translate_app.Application.UseCases.User.GetUserByEmail;
using translate_app.Application.UseCases.User.GetUserById;
using translate_app.Application.UseCases.User.UpdateUser;
using translate_app.Domain.Entities.DTOs;

namespace translate_app.Api.Controllers;

/// <summary>
/// Controle de acesso: todo endpoint exige login. O usuário comum só vê, edita e apaga a própria conta
/// (rotas /me). Listar ou mexer em outras contas é só para quem tem o papel "Admin".
/// </summary>
[Route("api/[controller]")]
[ApiController]
[Authorize]
public class UserController : ControllerBase
{
    private readonly IMediator _mediator;

    public UserController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        return this.ToActionResult(await _mediator.Send(new GetUserByIdQuery(userId.Value), cancellationToken));
    }

    [HttpPut("me")]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateUserDto dto, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        return this.ToActionResult(await _mediator.Send(new UpdateUserCommand(userId.Value, dto), cancellationToken));
    }

    [HttpDelete("me")]
    public async Task<IActionResult> DeleteMe(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        return this.ToActionResult(await _mediator.Send(new DeleteUserCommand(userId.Value), cancellationToken));
    }

    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetAllUsersQuery(), cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetUserByIdQuery(id), cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("by-email/{email}")]
    public async Task<IActionResult> GetByEmail(string email, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetUserByEmailQuery(email), cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new DeleteUserCommand(id), cancellationToken);
        return this.ToActionResult(result);
    }
}
