using application.Products.Commands;
using application.Products.Validators;
using FluentValidation.Results;

namespace UnitTests.Application;

public class ProductValidatorsTests
{
    private static readonly Guid CategoryId = Guid.NewGuid();

    private readonly CreateProductCommandValidator _create = new();
    private readonly UpdateProductCommandValidator _update = new();

    private static CreateProductCommand Create(
        string name = "Cuaderno",
        string sku = "CUA-001",
        decimal? price = 12.50m,
        string? description = null,
        string? barcode = null,
        Guid? categoryId = null) =>
        new(name, sku, price, description, barcode, categoryId ?? CategoryId);

    private static UpdateProductCommand Update(
        string name = "Cuaderno",
        string sku = "CUA-001",
        decimal? price = 12.50m,
        string? description = null,
        string? barcode = null,
        Guid? categoryId = null,
        bool? isActive = true) =>
        new(Guid.NewGuid(), name, sku, price, description, barcode, categoryId ?? CategoryId, isActive);

    private static void AssertFailsOn(ValidationResult result, string property, string? message = null)
    {
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error =>
            error.PropertyName == property && (message is null || error.ErrorMessage == message));
    }

    [Fact]
    public void Create_ValidCommand_Passes()
    {
        var result = _create.Validate(Create(description: "Con rayas", barcode: "7501234567890"));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Create_MissingOptionalFields_Passes()
    {
        Assert.True(_create.Validate(Create(description: null, barcode: null)).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_BlankName_Fails(string? name)
    {
        var result = _create.Validate(Create(name: name!));

        AssertFailsOn(result, nameof(CreateProductCommand.Name), "El nombre del producto es obligatorio.");
    }

    [Fact]
    public void Create_NameLongerThanMaxAfterTrim_Fails_AndAtMaxPasses()
    {
        var tooLong = _create.Validate(Create(name: new string('a', 101)));
        var atMax = _create.Validate(Create(name: $"  {new string('a', 100)}  "));

        AssertFailsOn(
            tooLong,
            nameof(CreateProductCommand.Name),
            "El nombre del producto no puede superar 100 caracteres.");
        Assert.True(atMax.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_BlankSku_Fails(string? sku)
    {
        var result = _create.Validate(Create(sku: sku!));

        AssertFailsOn(result, nameof(CreateProductCommand.Sku), "El SKU del producto es obligatorio.");
    }

    [Fact]
    public void Create_SkuLongerThanMax_Fails()
    {
        var result = _create.Validate(Create(sku: new string('a', 51)));

        AssertFailsOn(
            result,
            nameof(CreateProductCommand.Sku),
            "El SKU del producto no puede superar 50 caracteres.");
    }

    [Fact]
    public void Create_DescriptionAndBarcodeLongerThanMax_Fail()
    {
        var description = _create.Validate(Create(description: new string('a', 501)));
        var barcode = _create.Validate(Create(barcode: new string('1', 51)));

        AssertFailsOn(
            description,
            nameof(CreateProductCommand.Description),
            "La descripción del producto no puede superar 500 caracteres.");
        AssertFailsOn(
            barcode,
            nameof(CreateProductCommand.Barcode),
            "El código de barras del producto no puede superar 50 caracteres.");
    }

    [Fact]
    public void Create_MissingPrice_Fails()
    {
        var result = _create.Validate(Create(price: null));

        AssertFailsOn(result, nameof(CreateProductCommand.Price), "El precio del producto es obligatorio.");
    }

    [Theory]
    [InlineData("-0.01", "El precio del producto no puede ser negativo.")]
    [InlineData("10000000", "El precio del producto no puede superar 9999999.99.")]
    [InlineData("1.005", "El precio del producto no puede tener más de 2 decimales.")]
    public void Create_InvalidPrice_Fails(string price, string message)
    {
        var result = _create.Validate(
            Create(price: decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture)));

        AssertFailsOn(result, nameof(CreateProductCommand.Price), message);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("12.50")]
    [InlineData("9999999.99")]
    public void Create_ValidPrice_Passes(string price)
    {
        Assert.True(_create.Validate(
            Create(price: decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture))).IsValid);
    }

    [Fact]
    public void Create_MissingOrEmptyCategoryId_Fails()
    {
        var missing = _create.Validate(new CreateProductCommand("Cuaderno", "CUA-001", 1m, null, null, null));
        var empty = _create.Validate(Create(categoryId: Guid.Empty));

        AssertFailsOn(missing, nameof(CreateProductCommand.CategoryId), "La categoría del producto es obligatoria.");
        AssertFailsOn(empty, nameof(CreateProductCommand.CategoryId), "La categoría del producto es obligatoria.");
    }

    [Fact]
    public void Update_ValidCommand_Passes()
    {
        Assert.True(_update.Validate(Update(isActive: false)).IsValid);
    }

    [Fact]
    public void Update_MissingIsActive_Fails()
    {
        var result = _update.Validate(Update(isActive: null));

        AssertFailsOn(result, nameof(UpdateProductCommand.IsActive), "El estado del producto es obligatorio.");
    }

    [Fact]
    public void Update_AppliesTheSameRulesAsCreate()
    {
        AssertFailsOn(_update.Validate(Update(name: " ")), nameof(UpdateProductCommand.Name));
        AssertFailsOn(_update.Validate(Update(sku: " ")), nameof(UpdateProductCommand.Sku));
        AssertFailsOn(_update.Validate(Update(price: null)), nameof(UpdateProductCommand.Price));
        AssertFailsOn(_update.Validate(Update(price: -1m)), nameof(UpdateProductCommand.Price));
        AssertFailsOn(
            _update.Validate(Update(description: new string('a', 501))),
            nameof(UpdateProductCommand.Description));
        AssertFailsOn(
            _update.Validate(Update(barcode: new string('1', 51))),
            nameof(UpdateProductCommand.Barcode));
        AssertFailsOn(
            _update.Validate(Update(categoryId: Guid.Empty)),
            nameof(UpdateProductCommand.CategoryId));
    }
}
