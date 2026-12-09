namespace api.Contracts.Products;

/// <summary>Cuerpo de <c>PUT /api/products/{id}</c>; reemplaza todos los campos y el id viaja en la ruta.</summary>
/// <param name="Name">
/// Nullable para que la falta del campo la reporte FluentValidation (y no la validación implícita de MVC).
/// </param>
/// <param name="Sku">Nullable por la misma razón que <paramref name="Name"/>.</param>
/// <param name="Price">Obligatorio; nullable para que FluentValidation reporte su ausencia.</param>
/// <param name="CategoryId">Obligatorio; nullable para que FluentValidation reporte su ausencia.</param>
/// <param name="IsActive">Obligatorio; nullable para que FluentValidation reporte su ausencia.</param>
public sealed record UpdateProductRequest(
    string? Name,
    string? Sku,
    decimal? Price,
    string? Description,
    string? Barcode,
    Guid? CategoryId,
    bool? IsActive);
