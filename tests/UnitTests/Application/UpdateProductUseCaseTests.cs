using application.Common;
using application.Products.Commands;
using application.Products.UseCases;
using application.Products.Validators;
using domain.Categories;
using domain.Products;

namespace UnitTests.Application;

public class UpdateProductUseCaseTests
{
    private readonly FakeProductRepository _products = new();
    private readonly FakeCategoryRepository _categories = new();
    private readonly Category _category = Category.Create("Papelería", null);
    private readonly Category _otherCategory = Category.Create("Oficina", null);
    private readonly UpdateProductUseCase _useCase;

    public UpdateProductUseCaseTests()
    {
        _categories.Seed(_category, _otherCategory);
        _useCase = new UpdateProductUseCase(_products, _categories, new UpdateProductCommandValidator());
    }

    private Product SeedProduct(string sku = "CUA-001")
    {
        var product = Product.Create("Cuaderno", sku, 12.50m, "Antes", "111", _category.Id);
        _products.Seed(product);
        return product;
    }

    private static UpdateProductCommand Command(
        Guid id,
        Guid categoryId,
        string name = "  Libreta  ",
        string sku = "LIB-002",
        bool? isActive = true) =>
        new(id, name, sku, 20m, "Después", "222", categoryId, isActive);

    [Fact]
    public async Task ValidCommand_ChangesAllDataAndSaves()
    {
        var product = SeedProduct();

        var result = await _useCase.ExecuteAsync(Command(product.Id, _otherCategory.Id, isActive: false));

        Assert.True(result.IsSuccess);
        Assert.Equal(product.Id, result.Value.Id);
        Assert.Equal("Libreta", result.Value.Name);
        Assert.Equal("LIB-002", result.Value.Sku);
        Assert.Equal(20m, result.Value.Price);
        Assert.Equal("Después", result.Value.Description);
        Assert.Equal("222", result.Value.Barcode);
        Assert.Equal(_otherCategory.Id, result.Value.CategoryId);
        Assert.False(result.Value.IsActive);
        Assert.NotNull(result.Value.UpdatedAt);
        Assert.Equal(product.CreatedAt, result.Value.CreatedAt);
        Assert.Equal(1, _products.SaveChangesCalls);
    }

    [Fact]
    public async Task ReactivatesInactiveProduct()
    {
        var product = SeedProduct();
        product.Deactivate();

        var result = await _useCase.ExecuteAsync(Command(product.Id, _category.Id, isActive: true));

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.IsActive);
    }

    [Fact]
    public async Task InvalidCommand_ReturnsValidationErrorsWithoutTouchingRepositories()
    {
        var result = await _useCase.ExecuteAsync(
            new UpdateProductCommand(Guid.NewGuid(), " ", "", null, null, null, null, null));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Contains(nameof(UpdateProductCommand.IsActive), result.Error.ValidationErrors!.Keys);
        Assert.Equal(0, _products.Calls);
        Assert.Equal(0, _categories.Calls);
    }

    [Fact]
    public async Task UnknownProduct_ReturnsNotFound()
    {
        var id = Guid.NewGuid();

        var result = await _useCase.ExecuteAsync(Command(id, _category.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Contains(id.ToString(), result.Error.Message);
        Assert.Equal(0, _products.SaveChangesCalls);
    }

    [Fact]
    public async Task ChangingToUnknownCategory_ReturnsValidationErrorAndKeepsProduct()
    {
        var product = SeedProduct();

        var result = await _useCase.ExecuteAsync(Command(product.Id, Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal(
            ["La categoría no existe."],
            result.Error.ValidationErrors![nameof(UpdateProductCommand.CategoryId)]);
        Assert.Equal("Cuaderno", product.Name);
        Assert.Equal(_category.Id, product.CategoryId);
        Assert.Equal(0, _products.SaveChangesCalls);
    }

    [Fact]
    public async Task ChangingToInactiveCategory_ReturnsValidationErrorAndKeepsProduct()
    {
        var product = SeedProduct();
        _otherCategory.Deactivate();

        var result = await _useCase.ExecuteAsync(Command(product.Id, _otherCategory.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal(
            ["La categoría está inactiva."],
            result.Error.ValidationErrors![nameof(UpdateProductCommand.CategoryId)]);
        Assert.Equal(_category.Id, product.CategoryId);
        Assert.Equal(0, _products.SaveChangesCalls);
    }

    [Fact]
    public async Task KeepingCategory_DoesNotRequireItToBeActive()
    {
        // D-06: la categoría solo se exige activa al crear o al cambiarla; si no cambia, se puede seguir editando.
        var product = SeedProduct();
        _category.Deactivate();

        var result = await _useCase.ExecuteAsync(Command(product.Id, _category.Id));

        Assert.True(result.IsSuccess);
        Assert.Equal("Libreta", result.Value.Name);
        Assert.Equal(_category.Id, result.Value.CategoryId);
    }

    [Fact]
    public async Task SkuOfAnotherProduct_ReturnsConflictAndKeepsProduct()
    {
        var product = SeedProduct();
        _products.Seed(Product.Create("Otro", "LIB-002", 1m, null, null, _category.Id));

        var result = await _useCase.ExecuteAsync(Command(product.Id, _category.Id, sku: "lib-002"));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal("CUA-001", product.Sku);
        Assert.Equal(0, _products.SaveChangesCalls);
    }

    [Fact]
    public async Task KeepingOwnSku_IsNotAConflict()
    {
        var product = SeedProduct();

        var result = await _useCase.ExecuteAsync(Command(product.Id, _category.Id, sku: "cua-001"));

        Assert.True(result.IsSuccess);
        Assert.Equal("cua-001", result.Value.Sku);
    }

    [Fact]
    public async Task SkuConflictOnSave_ReturnsConflict()
    {
        var product = SeedProduct();
        _products.ThrowConflictOnSave = true;

        var result = await _useCase.ExecuteAsync(Command(product.Id, _category.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
    }

    [Fact]
    public async Task ProductDeletedBeforeSave_ReturnsNotFound()
    {
        var product = SeedProduct();
        _products.ThrowNotFoundOnSave = true;

        var result = await _useCase.ExecuteAsync(Command(product.Id, _category.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }
}
