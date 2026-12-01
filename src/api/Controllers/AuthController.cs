using System.Security.Claims;
using api.Contracts.Auth;
using application.Users.Commands;
using application.Users.Dtos;
using application.Users.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(RegisterUserUseCase registerUser, LoginUseCase login) : ApiControllerBase
{
    /// <summary>Registra un usuario. Es público (D-02).</summary>
    [HttpPost("register")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<UserResponse>> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var command = new RegisterUserCommand(
            request.Email ?? string.Empty,
            request.Password ?? string.Empty,
            request.FullName);
        var result = await registerUser.ExecuteAsync(command, cancellationToken);

        // Sin Location: no hay un endpoint para consultar un usuario por id.
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, result.Value)
            : ToProblem(result.Error!);
    }

    /// <summary>Devuelve un access token JWT si las credenciales son correctas (D-04).</summary>
    [HttpPost("login")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var command = new LoginCommand(request.Email ?? string.Empty, request.Password ?? string.Empty);
        var result = await login.ExecuteAsync(command, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : ToProblem(result.Error!);
    }

    /// <summary>Datos del usuario autenticado, leídos del token. Sirve para probar el token (D-05).</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public ActionResult<CurrentUserResponse> Me()
    {
        // MapInboundClaims = false (Program.cs): los claims llegan con su nombre del JWT (sub, email).
        // Un token bien firmado pero sin estos claims es un token que esta API no emite: 401, no 500.
        if (!Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id)
            || User.FindFirstValue(JwtRegisteredClaimNames.Email) is not { Length: > 0 } email)
        {
            return Unauthorized();
        }

        return Ok(new CurrentUserResponse(id, email));
    }
}
