using domain.Common;
using domain.Products;

namespace UnitTests.Domain;

public class ProductTests
{
    private static readonly Guid CategoryId = Guid.NewGuid();

    private static Product NewProduct() =>
        Product.Create("Cuaderno", "CUA-001", 12.50m, "Cuaderno de 100 hojas", "7501234567890", CategoryId);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithBlankName_Throws(string? name)
    {
        Assert.Throws<DomainException>(() => Product.Create(name!, "CUA-001", 1m, null, null, CategoryId));
    }

    [Fact]
    public void Create_WithNameLongerThanMax_Throws()
    {
        var name = new string('a', Product.NameMaxLength + 1);

        Assert.Throws<DomainException>(() => Product.Create(name, "CUA-001", 1m, null, null, CategoryId));
    }

    [Fact]
    public void Create_WithNameAtMaxAfterTrim_Succeeds()
    {
        var name = $"  {new string('a', Product.NameMaxLength)}  ";

        var product = Product.Create(name, "CUA-001", 1m, null, null, CategoryId);

        Assert.Equal(Product.NameMaxLength, product.Name.Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithBlankSku_Throws(string? sku)
    {
        Assert.Throws<DomainException>(() => Product.Create("Cuaderno", sku!, 1m, null, null, CategoryId));
    }

    [Fact]
    public void Create_WithSkuLongerThanMax_Throws()
    {
        var sku = new string('a', Product.SkuMaxLength + 1);

        Assert.Throws<DomainException>(() => Product.Create("Cuaderno", sku, 1m, null, null, CategoryId));
    }

    [Fact]
    public void Create_WithSkuAtMaxAfterTrim_Succeeds()
    {
        var sku = $"  {new string('a', Product.SkuMaxLength)}  ";

        var product = Product.Create("Cuaderno", sku, 1m, null, null, CategoryId);

        Assert.Equal(Product.SkuMaxLength, product.Sku.Length);
    }

    [Fact]
    public void Create_WithDescriptionLongerThanMax_Throws()
    {
        var description = new string('a', Product.DescriptionMaxLength + 1);

        Assert.Throws<DomainException>(() => Product.Create("Cuaderno", "CUA-001", 1m, description, null, CategoryId));
    }

    [Fact]
    public void Create_WithBarcodeLongerThanMax_Throws()
    {
        var barcode = new string('1', Product.BarcodeMaxLength + 1);

        Assert.Throws<DomainException>(() => Product.Create("Cuaderno", "CUA-001", 1m, null, barcode, CategoryId));
    }

    [Fact]
    public void Create_TrimsAllTexts()
    {
        var product = Product.Create("  Cuaderno  ", "  CUA-001  ", 1m, "  Con rayas  ", "  7501234567890  ", CategoryId);

        Assert.Equal("Cuaderno", product.Name);
        Assert.Equal("CUA-001", product.Sku);
        Assert.Equal("Con rayas", product.Description);
        Assert.Equal("7501234567890", product.Barcode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankDescriptionAndBarcode_StoresNull(string? value)
    {
        var product = Product.Create("Cuaderno", "CUA-001", 1m, value, value, CategoryId);

        Assert.Null(product.Description);
        Assert.Null(product.Barcode);
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("-1")]
    public void Create_WithNegativePrice_Throws(string price)
    {
        Assert.Throws<DomainException>(() =>
            Product.Create("Cuaderno", "CUA-001", decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture), null, null, CategoryId));
    }

    [Theory]
    [InlineData("0.001")]
    [InlineData("12.505")]
    public void Create_WithMoreThanTwoDecimals_Throws(string price)
    {
        Assert.Throws<DomainException>(() =>
            Product.Create("Cuaderno", "CUA-001", decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture), null, null, CategoryId));
    }

    [Fact]
    public void Create_WithPriceAboveMax_Throws()
    {
        Assert.Throws<DomainException>(() =>
            Product.Create("Cuaderno", "CUA-001", Product.PriceMax + 0.01m, null, null, CategoryId));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0.5")]
    [InlineData("12.50")]
    [InlineData("9999999.99")]
    public void Create_WithValidPrice_KeepsPrice(string price)
    {
        var value = decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture);

        var product = Product.Create("Cuaderno", "CUA-001", value, null, null, CategoryId);

        Assert.Equal(value, product.Price);
    }

    [Fact]
    public void Create_SetsIdentityCategoryAndAuditDefaults()
    {
        var before = DateTime.UtcNow;

        var product = NewProduct();

        Assert.NotEqual(Guid.Empty, product.Id);
        Assert.Equal(CategoryId, product.CategoryId);
        Assert.True(product.IsActive);
        Assert.Equal(DateTimeKind.Utc, product.CreatedAt.Kind);
        Assert.InRange(product.CreatedAt, before, DateTime.UtcNow);
        Assert.Null(product.UpdatedAt);
    }

    [Fact]
    public void Create_GeneratesDifferentIds()
    {
        Assert.NotEqual(NewProduct().Id, NewProduct().Id);
    }

    [Fact]
    public void Update_ChangesDataAndSetsUpdatedAt()
    {
        var product = NewProduct();
        var otherCategory = Guid.NewGuid();

        product.Update("  Libreta  ", "  LIB-002  ", 20m, "   ", "   ", otherCategory);

        Assert.Equal("Libreta", product.Name);
        Assert.Equal("LIB-002", product.Sku);
        Assert.Equal(20m, product.Price);
        Assert.Null(product.Description);
        Assert.Null(product.Barcode);
        Assert.Equal(otherCategory, product.CategoryId);
        Assert.NotNull(product.UpdatedAt);
        Assert.Equal(DateTimeKind.Utc, product.UpdatedAt.Value.Kind);
        Assert.True(product.UpdatedAt >= product.CreatedAt);
    }

    [Fact]
    public void Update_KeepsIdAndCreatedAt()
    {
        var product = NewProduct();
        var id = product.Id;
        var createdAt = product.CreatedAt;

        product.Update("Libreta", "LIB-002", 20m, null, null, CategoryId);

        Assert.Equal(id, product.Id);
        Assert.Equal(createdAt, product.CreatedAt);
    }

    [Theory]
    [InlineData("", "LIB-002", "1")]
    [InlineData("   ", "LIB-002", "1")]
    [InlineData("Libreta", "", "1")]
    [InlineData("Libreta", "   ", "1")]
    [InlineData("Libreta", "LIB-002", "-1")]
    [InlineData("Libreta", "LIB-002", "1.005")]
    public void Update_WithInvalidData_ThrowsAndKeepsState(string name, string sku, string price)
    {
        var product = NewProduct();

        Assert.Throws<DomainException>(() => product.Update(
            name,
            sku,
            decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture),
            "Otra descripción",
            "999",
            Guid.NewGuid()));

        AssertUnchanged(product);
    }

    [Fact]
    public void Update_WithTextsLongerThanMax_ThrowsAndKeepsState()
    {
        var product = NewProduct();

        Assert.Throws<DomainException>(() => product.Update(
            "Libreta", "LIB-002", 20m, new string('a', Product.DescriptionMaxLength + 1), null, Guid.NewGuid()));
        Assert.Throws<DomainException>(() => product.Update(
            "Libreta", "LIB-002", 20m, null, new string('1', Product.BarcodeMaxLength + 1), Guid.NewGuid()));
        Assert.Throws<DomainException>(() => product.Update(
            new string('a', Product.NameMaxLength + 1), "LIB-002", 20m, null, null, Guid.NewGuid()));
        Assert.Throws<DomainException>(() => product.Update(
            "Libreta", new string('a', Product.SkuMaxLength + 1), 20m, null, null, Guid.NewGuid()));

        AssertUnchanged(product);
    }

    [Fact]
    public void Deactivate_WhenActive_SetsInactiveAndUpdatedAt()
    {
        var product = NewProduct();

        product.Deactivate();

        Assert.False(product.IsActive);
        Assert.NotNull(product.UpdatedAt);
    }

    [Fact]
    public void Activate_WhenInactive_SetsActiveAndUpdatedAt()
    {
        var product = NewProduct();
        product.Deactivate();
        var deactivatedAt = product.UpdatedAt!.Value;
        WaitForClockToPass(deactivatedAt);

        product.Activate();

        Assert.True(product.IsActive);
        Assert.True(product.UpdatedAt > deactivatedAt);
    }

    [Fact]
    public void Activate_WhenAlreadyActive_DoesNotSetUpdatedAt()
    {
        var product = NewProduct();

        product.Activate();

        Assert.True(product.IsActive);
        Assert.Null(product.UpdatedAt);
    }

    [Fact]
    public void Deactivate_WhenAlreadyInactive_DoesNotChangeUpdatedAt()
    {
        var product = NewProduct();
        product.Deactivate();
        var deactivatedAt = product.UpdatedAt!.Value;
        WaitForClockToPass(deactivatedAt);

        product.Deactivate();

        Assert.False(product.IsActive);
        Assert.Equal(deactivatedAt, product.UpdatedAt);
    }

    // Los datos originales de NewProduct(); una validación fallida no debe haber cambiado nada.
    private static void AssertUnchanged(Product product)
    {
        Assert.Equal("Cuaderno", product.Name);
        Assert.Equal("CUA-001", product.Sku);
        Assert.Equal(12.50m, product.Price);
        Assert.Equal("Cuaderno de 100 hojas", product.Description);
        Assert.Equal("7501234567890", product.Barcode);
        Assert.Equal(CategoryId, product.CategoryId);
        Assert.Null(product.UpdatedAt);
    }

    // Product usa DateTime.UtcNow: esperar a que el reloj avance garantiza que un Touch() posterior
    // deje una fecha distinta.
    private static void WaitForClockToPass(DateTime moment) =>
        SpinWait.SpinUntil(() => DateTime.UtcNow > moment);
}
