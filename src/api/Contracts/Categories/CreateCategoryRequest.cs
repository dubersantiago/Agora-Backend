namespace api.Contracts.Categories;

/// <summary>Cuerpo de <c>POST /api/categories</c>; la categoría se crea siempre activa (D-11).</summary>
/// <param name="Name">
/// Nullable para que la falta del campo la reporte FluentValidation (y no la validación implícita de MVC).
/// </param>
public sealed record CreateCategoryRequest(string? Name, string? Description);
