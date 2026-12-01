namespace api.Contracts.Categories;

/// <summary>Cuerpo de <c>PUT /api/categories/{id}</c>; el id viaja en la ruta.</summary>
/// <param name="Name">
/// Nullable para que la falta del campo la reporte FluentValidation (y no la validación implícita de MVC).
/// </param>
/// <param name="IsActive">Obligatorio; nullable para que FluentValidation reporte su ausencia.</param>
public sealed record UpdateCategoryRequest(string? Name, string? Description, bool? IsActive);
