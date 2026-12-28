namespace api.Contracts.Users;

/// <summary>Cuerpo de <c>PUT /api/users/{id}/password</c>; el id viaja en la ruta.</summary>
/// <param name="Password">Obligatorio; nullable para que FluentValidation reporte su ausencia.</param>
public sealed record UpdateUserPasswordRequest(string? Password);
