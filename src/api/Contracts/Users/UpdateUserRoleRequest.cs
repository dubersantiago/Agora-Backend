namespace api.Contracts.Users;

/// <summary>Cuerpo de <c>PUT /api/users/{id}/role</c>; el id viaja en la ruta.</summary>
/// <param name="Role">Obligatorio; nullable para que FluentValidation reporte su ausencia.</param>
public sealed record UpdateUserRoleRequest(string? Role);
