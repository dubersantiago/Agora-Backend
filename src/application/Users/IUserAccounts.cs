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
    /// Crea el usuario con el rol indicado y lo registra en la bitácora a nombre de <paramref name="actor"/>, todo o
    /// nada. Devuelve <see cref="ErrorType.Conflict"/> si el email ya está registrado y
    /// <see cref="ErrorType.Validation"/> si la contraseña no cumple la política o Identity rechaza el email.
    /// </summary>
    Task<Result<UserResponse>> CreateAsync(
        string email,
        string password,
        string? fullName,
        string role,
        Actor actor,
        CancellationToken cancellationToken);

    /// <summary>
    /// Activa o desactiva el usuario, corta sus sesiones y lo registra en la bitácora a nombre de
    /// <paramref name="actor"/>, todo o nada. Si ya está en ese estado no cambia ni registra nada. Devuelve
    /// <see cref="ErrorType.NotFound"/> si el usuario no existe.
    /// </summary>
    Task<Result> SetActiveAsync(Guid userId, bool isActive, Actor actor, CancellationToken cancellationToken);

    /// <summary>
    /// Deja al usuario solo con <paramref name="role"/>, corta sus sesiones y lo registra en la bitácora a nombre de
    /// <paramref name="actor"/>, todo o nada. Si ya tiene solo ese rol no cambia ni registra nada. Devuelve
    /// <see cref="ErrorType.NotFound"/> si el usuario no existe.
    /// </summary>
    Task<Result> SetRoleAsync(Guid userId, string role, Actor actor, CancellationToken cancellationToken);

    /// <summary>
    /// Cambia la contraseña, corta las sesiones del usuario y lo registra en la bitácora a nombre de
    /// <paramref name="actor"/> (sin la contraseña), todo o nada. Devuelve <see cref="ErrorType.NotFound"/> si el
    /// usuario no existe y <see cref="ErrorType.Validation"/> si la contraseña no cumple la política.
    /// </summary>
    Task<Result> SetPasswordAsync(Guid userId, string password, Actor actor, CancellationToken cancellationToken);

    /// <summary>
    /// Todos los usuarios, ordenados por email. Si uno tiene dos roles (lo puede dejar <c>AdminSeeder</c>) se informa
    /// <c>Admin</c>, que es el permiso que tiene de verdad.
    /// </summary>
    Task<IReadOnlyList<UserListItemResponse>> ListAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Devuelve el usuario si el email existe, la contraseña es correcta y está activo; si no, <c>null</c> (sin
    /// distinguir qué falló).
    /// </summary>
    Task<UserResponse?> FindByCredentialsAsync(string email, string password, CancellationToken cancellationToken);

    /// <summary>Sello de seguridad de un usuario existente; va en el token para poder invalidarlo.</summary>
    Task<string> GetSecurityStampAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Nombres de los roles del usuario; vacío si no tiene ninguno.</summary>
    Task<IReadOnlyList<string>> GetRolesAsync(Guid userId, CancellationToken cancellationToken);
}
