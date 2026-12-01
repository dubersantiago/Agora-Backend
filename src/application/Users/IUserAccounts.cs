using application.Common;
using application.Users.Dtos;

namespace application.Users;

/// <summary>
/// Cuentas de usuario (USR-001 D-01). La implementa infraestructura con ASP.NET Core Identity para que
/// <c>application</c> y <c>domain</c> no dependan de Identity.
/// </summary>
public interface IUserAccounts
{
    /// <summary>
    /// Crea el usuario. Devuelve <see cref="ErrorType.Conflict"/> si el email ya está registrado y
    /// <see cref="ErrorType.Validation"/> si la contraseña no cumple la política o Identity rechaza el email.
    /// </summary>
    Task<Result<UserResponse>> CreateAsync(
        string email,
        string password,
        string? fullName,
        CancellationToken cancellationToken);
}
