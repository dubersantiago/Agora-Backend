using domain.Common;

namespace domain.Products;

public sealed class Product
{
    public const int NameMaxLength = 100;
    public const int SkuMaxLength = 50;
    public const int DescriptionMaxLength = 500;
    public const int BarcodeMaxLength = 50;

    /// <summary>Precio máximo permitido; coincide con la columna <c>decimal(10,2)</c>.</summary>
    public const decimal PriceMax = 9_999_999.99m;

    public const int PriceDecimals = 2;

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Sku { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public string? Description { get; private set; }
    public string? Barcode { get; private set; }
    public Guid CategoryId { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>Fecha de creación en UTC.</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>Fecha de la última modificación en UTC; nula hasta la primera edición.</summary>
    public DateTime? UpdatedAt { get; private set; }

    // Requerido por EF Core.
    private Product()
    {
    }

    /// <summary>Crea un producto activo.</summary>
    public static Product Create(
        string name,
        string sku,
        decimal price,
        string? description,
        string? barcode,
        Guid categoryId)
    {
        return new Product
        {
            Id = Guid.NewGuid(),
            Name = NormalizeName(name),
            Sku = NormalizeSku(sku),
            Price = ValidatePrice(price),
            Description = NormalizeDescription(description),
            Barcode = NormalizeBarcode(barcode),
            CategoryId = categoryId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };
    }

    public void Update(
        string name,
        string sku,
        decimal price,
        string? description,
        string? barcode,
        Guid categoryId)
    {
        // Validar todos los campos antes de asignar para no dejar la entidad a medio cambiar.
        var normalizedName = NormalizeName(name);
        var normalizedSku = NormalizeSku(sku);
        var validPrice = ValidatePrice(price);
        var normalizedDescription = NormalizeDescription(description);
        var normalizedBarcode = NormalizeBarcode(barcode);

        Name = normalizedName;
        Sku = normalizedSku;
        Price = validPrice;
        Description = normalizedDescription;
        Barcode = normalizedBarcode;
        CategoryId = categoryId;
        Touch();
    }

    public void Activate()
    {
        if (IsActive)
        {
            return;
        }

        IsActive = true;
        Touch();
    }

    public void Deactivate()
    {
        if (!IsActive)
        {
            return;
        }

        IsActive = false;
        Touch();
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;

    private static string NormalizeName(string name) =>
        TextRules.Required(name, NameMaxLength, "El nombre del producto");

    private static string NormalizeSku(string sku) =>
        TextRules.Required(sku, SkuMaxLength, "El SKU del producto");

    private static string? NormalizeDescription(string? description) =>
        TextRules.Optional(description, DescriptionMaxLength, "La descripción del producto");

    private static string? NormalizeBarcode(string? barcode) =>
        TextRules.Optional(barcode, BarcodeMaxLength, "El código de barras del producto");

    private static decimal ValidatePrice(decimal price)
    {
        if (price < 0)
        {
            throw new DomainException("El precio del producto no puede ser negativo.");
        }

        if (price > PriceMax)
        {
            throw new DomainException(
                FormattableString.Invariant($"El precio del producto no puede superar {PriceMax:0.00}."));
        }

        if (decimal.Round(price, PriceDecimals) != price)
        {
            throw new DomainException($"El precio del producto no puede tener más de {PriceDecimals} decimales.");
        }

        return price;
    }
}
