namespace application.Products.Commands;

/// <summary>Reemplaza todos los campos del producto (D-05).</summary>
/// <param name="Price">Obligatorio; es nullable para que el validador detecte que no vino informado.</param>
/// <param name="CategoryId">Obligatorio; es nullable para que el validador detecte que no vino informado.</param>
/// <param name="IsActive">Obligatorio; es nullable para que el validador detecte que no vino informado.</param>
public sealed record UpdateProductCommand(
    Guid Id,
    string Name,
    string Sku,
    decimal? Price,
    string? Description,
    string? Barcode,
    Guid? CategoryId,
    bool? IsActive);
