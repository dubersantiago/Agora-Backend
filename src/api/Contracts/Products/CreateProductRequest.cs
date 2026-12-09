namespace api.Contracts.Products;

/// <summary>Cuerpo de <c>POST /api/products</c>; el producto se crea siempre activo.</summary>
/// <param name="Name">
/// Nullable para que la falta del campo la reporte FluentValidation (y no la validación implícita de MVC).
/// </param>
/// <param name="Sku">Nullable por la misma razón que <paramref name="Name"/>.</param>
/// <param name="Price">Obligatorio; nullable para que FluentValidation reporte su ausencia.</param>
/// <param name="CategoryId">Obligatorio; nullable para que FluentValidation reporte su ausencia.</param>
public sealed record CreateProductRequest(
    string? Name,
    string? Sku,
    decimal? Price,
    string? Description,
    string? Barcode,
    Guid? CategoryId);
