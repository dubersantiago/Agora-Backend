namespace api.Contracts.Auth;

/// <summary>
/// Respuesta de <c>GET /api/auth/me</c>: los datos del usuario que trae el token (USR-001 D-05).
/// <paramref name="Roles"/> son los roles del token (USR-002 D-01); vacío si no tiene ninguno.
/// </summary>
public sealed record CurrentUserResponse(Guid Id, string Email, IReadOnlyList<string> Roles);
