using api.Contracts.Users;
using application.Users.Commands;
using application.Users.UseCases;
using infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

/// <summary>Administración de usuarios. Solo el admin (BE-03).</summary>
[ApiController]
[Route("api/users")]
[Authorize(Roles = AppRoles.Admin)]
public sealed class UsersController(ChangeUserStatusUseCase changeStatus) : ApiControllerBase
{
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
}
