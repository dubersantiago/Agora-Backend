namespace api.Contracts.Users;

/// <summary>Cuerpo de <c>PUT /api/users/{id}/status</c>; el id viaja en la ruta.</summary>
/// <param name="IsActive">Obligatorio; nullable para que FluentValidation reporte su ausencia.</param>
public sealed record UpdateUserStatusRequest(bool? IsActive);
