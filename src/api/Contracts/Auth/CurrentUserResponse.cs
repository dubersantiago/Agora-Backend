namespace api.Contracts.Auth;

/// <summary>Respuesta de <c>GET /api/auth/me</c>: los datos del usuario que trae el token (D-05).</summary>
public sealed record CurrentUserResponse(Guid Id, string Email);
