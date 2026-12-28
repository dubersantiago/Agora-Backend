namespace api.Contracts.Auth;

/// <summary>Cuerpo de <c>POST /api/auth/register</c> (D-02). <c>Role</c> es opcional (BE-01).</summary>
/// <remarks>
/// Campos nullable para que la falta de uno la reporte FluentValidation (y no la validación implícita de MVC).
/// </remarks>
public sealed record RegisterRequest(string? Email, string? Password, string? FullName, string? Role);
