using api.Contracts.Users;
using application.Users.Commands;
using application.Users.Dtos;
using application.Users.UseCases;
using infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>Administración de usuarios. Solo el admin (BE-03).</summary>
[ApiController]
[Route("api/users")]
[Authorize(Roles = AppRoles.Admin)]
public sealed class UsersController(
    ListUsersUseCase listUsers,
    ChangeUserStatusUseCase changeStatus,
    ChangeUserRoleUseCase changeRole,
    ChangeUserPasswordUseCase changePassword) : ApiControllerBase
{
    /// <summary>Lista todos los usuarios, activos e inactivos.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<UserListItemResponse>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<UserListItemResponse>>> List(CancellationToken cancellationToken)
    {
        var users = await listUsers.ExecuteAsync(cancellationToken);
        return Ok(users);
    }

    /// <summary>Activa o desactiva un usuario. El admin no puede desactivarse a sí mismo.</summary>
    [HttpPut("{id:guid}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (CurrentActor() is not { } actor)
        {
            return Unauthorized();
        }

        var command = new ChangeUserStatusCommand(id, request.IsActive);
        var result = await changeStatus.ExecuteAsync(command, actor, cancellationToken);

        return result.IsSuccess ? NoContent() : ToProblem(result.Error!);
    }

    /// <summary>Cambia el rol de un usuario. El admin no puede cambiar el suyo.</summary>
    [HttpPut("{id:guid}/role")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> UpdateRole(
        Guid id,
        UpdateUserRoleRequest request,
        CancellationToken cancellationToken)
    {
        if (CurrentActor() is not { } actor)
        {
            return Unauthorized();
        }

        var command = new ChangeUserRoleCommand(id, request.Role);
        var result = await changeRole.ExecuteAsync(command, actor, cancellationToken);

        return result.IsSuccess ? NoContent() : ToProblem(result.Error!);
    }

    /// <summary>Pone una clave nueva a un usuario; sus sesiones abiertas dejan de servir.</summary>
    [HttpPut("{id:guid}/password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> UpdatePassword(
        Guid id,
        UpdateUserPasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (CurrentActor() is not { } actor)
        {
            return Unauthorized();
        }

        var command = new ChangeUserPasswordCommand(id, request.Password);
        var result = await changePassword.ExecuteAsync(command, actor, cancellationToken);

        return result.IsSuccess ? NoContent() : ToProblem(result.Error!);
    }
}
