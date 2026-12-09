namespace application.Products.Commands;

/// <summary>Alta de producto; el producto se crea siempre activo.</summary>
/// <param name="Price">Obligatorio; es nullable para que el validador detecte que no vino informado.</param>
/// <param name="CategoryId">Obligatorio; es nullable para que el validador detecte que no vino informado.</param>
public sealed record CreateProductCommand(
    string Name,
    string Sku,
    decimal? Price,
    string? Description,
    string? Barcode,
    Guid? CategoryId);
