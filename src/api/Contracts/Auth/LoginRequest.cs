namespace api.Contracts.Auth;

/// <summary>Cuerpo de <c>POST /api/auth/login</c> (D-03).</summary>
/// <remarks>Campos nullable por el mismo motivo que <see cref="RegisterRequest"/>.</remarks>
public sealed record LoginRequest(string? Email, string? Password);
