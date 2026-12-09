using application.Common;
using application.Products.Commands;
using application.Products.UseCases;
using application.Products.Validators;
using domain.Categories;
using domain.Products;

namespace UnitTests.Application;

public class CreateProductUseCaseTests
{
    private readonly FakeProductRepository _products = new();
    private readonly FakeCategoryRepository _categories = new();
    private readonly Category _category = Category.Create("Papelería", null);
    private readonly CreateProductUseCase _useCase;

    public CreateProductUseCaseTests()
    {
        _categories.Seed(_category);
        _useCase = new CreateProductUseCase(_products, _categories, new CreateProductCommandValidator());
    }

    private CreateProductCommand Command(string sku = "CUA-001", Guid? categoryId = null) =>
        new("  Cuaderno  ", sku, 12.50m, "  Con rayas  ", "7501234567890", categoryId ?? _category.Id);

    [Fact]
    public async Task ValidCommand_CreatesActiveProductAndSaves()
    {
        var result = await _useCase.ExecuteAsync(Command());

        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value.Id);
        Assert.Equal("Cuaderno", result.Value.Name);
        Assert.Equal("CUA-001", result.Value.Sku);
        Assert.Equal(12.50m, result.Value.Price);
        Assert.Equal("Con rayas", result.Value.Description);
        Assert.Equal("7501234567890", result.Value.Barcode);
        Assert.Equal(_category.Id, result.Value.CategoryId);
        Assert.True(result.Value.IsActive);
        Assert.Null(result.Value.UpdatedAt);
        Assert.Single(_products.Stored);
        Assert.Equal(1, _products.SaveChangesCalls);
    }

    [Fact]
    public async Task InvalidCommand_ReturnsValidationErrorsWithoutTouchingRepositories()
    {
        var result = await _useCase.ExecuteAsync(new CreateProductCommand(" ", "", null, null, null, null));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Contains(nameof(CreateProductCommand.Name), result.Error.ValidationErrors!.Keys);
        Assert.Contains(nameof(CreateProductCommand.Sku), result.Error.ValidationErrors.Keys);
        Assert.Contains(nameof(CreateProductCommand.Price), result.Error.ValidationErrors.Keys);
        Assert.Contains(nameof(CreateProductCommand.CategoryId), result.Error.ValidationErrors.Keys);
        Assert.Equal(0, _products.Calls);
        Assert.Equal(0, _categories.Calls);
    }

    [Fact]
    public async Task UnknownCategory_ReturnsValidationErrorOnCategoryId()
    {
        var result = await _useCase.ExecuteAsync(Command(categoryId: Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal(
            ["La categoría no existe."],
            result.Error.ValidationErrors![nameof(CreateProductCommand.CategoryId)]);
        Assert.Empty(_products.Stored);
        Assert.Equal(0, _products.SaveChangesCalls);
    }

    [Fact]
    public async Task InactiveCategory_ReturnsValidationErrorOnCategoryId()
    {
        _category.Deactivate();

        var result = await _useCase.ExecuteAsync(Command());

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal(
            ["La categoría está inactiva."],
            result.Error.ValidationErrors![nameof(CreateProductCommand.CategoryId)]);
        Assert.Empty(_products.Stored);
        Assert.Equal(0, _products.SaveChangesCalls);
    }

    [Theory]
    [InlineData("CUA-001")]
    [InlineData("cua-001")]
    [InlineData("  CUA-001  ")]
    public async Task DuplicateSku_ReturnsConflictWithoutSaving(string sku)
    {
        _products.Seed(Product.Create("Otro", "CUA-001", 1m, null, null, _category.Id));

        var result = await _useCase.ExecuteAsync(Command(sku));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal("Ya existe un producto con ese SKU.", result.Error.Message);
        Assert.Single(_products.Stored);
        Assert.Equal(0, _products.SaveChangesCalls);
    }

    [Fact]
    public async Task SameNameWithDifferentSku_IsAllowed()
    {
        _products.Seed(Product.Create("Cuaderno", "OTRO-1", 1m, null, null, _category.Id));

        var result = await _useCase.ExecuteAsync(Command());

        Assert.True(result.IsSuccess);
        Assert.Equal(2, _products.Stored.Count);
    }

    [Fact]
    public async Task SkuConflictOnSave_ReturnsConflict()
    {
        _products.ThrowConflictOnSave = true;

        var result = await _useCase.ExecuteAsync(Command());

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
    }
}
