using application.Common;
using application.Products.Commands;
using application.Products.UseCases;
using application.Products.Validators;
using domain.Audit;
using domain.Categories;
using domain.Products;

namespace UnitTests.Application;

public class UpdateProductUseCaseTests
{
    private readonly FakeProductRepository _products = new();
    private readonly FakeCategoryRepository _categories = new();
    private readonly FakeAuditRepository _audit = new();
    private readonly Actor _actor = new(Guid.NewGuid(), "admin@agora.test");
    private readonly Category _category = Category.Create("Papelería", null);
    private readonly Category _otherCategory = Category.Create("Oficina", null);
    private readonly UpdateProductUseCase _useCase;

    public UpdateProductUseCaseTests()
    {
        _categories.Seed(_category, _otherCategory);
        _useCase = new UpdateProductUseCase(_products, _categories, _audit, new UpdateProductCommandValidator());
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

        var result = await _useCase.ExecuteAsync(Command(product.Id, _otherCategory.Id, isActive: false), _actor);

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

        var result = await _useCase.ExecuteAsync(Command(product.Id, _category.Id, isActive: true), _actor);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.IsActive);
    }

    [Fact]
    public async Task InvalidCommand_ReturnsValidationErrorsWithoutTouchingRepositories()
    {
        var result = await _useCase.ExecuteAsync(
            new UpdateProductCommand(Guid.NewGuid(), " ", "", null, null, null, null, null), _actor);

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

        var result = await _useCase.ExecuteAsync(Command(id, _category.Id), _actor);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Contains(id.ToString(), result.Error.Message);
        Assert.Equal(0, _products.SaveChangesCalls);
    }

    [Fact]
    public async Task ChangingToUnknownCategory_ReturnsValidationErrorAndKeepsProduct()
    {
        var product = SeedProduct();

        var result = await _useCase.ExecuteAsync(Command(product.Id, Guid.NewGuid()), _actor);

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

        var result = await _useCase.ExecuteAsync(Command(product.Id, _otherCategory.Id), _actor);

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

        var result = await _useCase.ExecuteAsync(Command(product.Id, _category.Id), _actor);

        Assert.True(result.IsSuccess);
        Assert.Equal("Libreta", result.Value.Name);
        Assert.Equal(_category.Id, result.Value.CategoryId);
    }

    [Fact]
    public async Task SkuOfAnotherProduct_ReturnsConflictAndKeepsProduct()
    {
        var product = SeedProduct();
        _products.Seed(Product.Create("Otro", "LIB-002", 1m, null, null, _category.Id));

        var result = await _useCase.ExecuteAsync(Command(product.Id, _category.Id, sku: "lib-002"), _actor);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal("CUA-001", product.Sku);
        Assert.Equal(0, _products.SaveChangesCalls);
    }

    [Fact]
    public async Task KeepingOwnSku_IsNotAConflict()
    {
        var product = SeedProduct();

        var result = await _useCase.ExecuteAsync(Command(product.Id, _category.Id, sku: "cua-001"), _actor);

        Assert.True(result.IsSuccess);
        Assert.Equal("cua-001", result.Value.Sku);
    }

    private UpdateProductCommand Unchanged(Product product) =>
        new(product.Id, product.Name, product.Sku, product.Price, product.Description, product.Barcode,
            product.CategoryId, product.IsActive);

    [Fact]
    public async Task PriceChange_AuditsOnlyThePrice()
    {
        var product = SeedProduct();

        await _useCase.ExecuteAsync(Unchanged(product) with { Price = 20m }, _actor);

        var entry = Assert.Single(_audit.Entries);
        Assert.Equal(AuditActions.PriceChanged, entry.Action);
        Assert.Equal(_actor.Email, entry.UserName);
        Assert.Equal(product.Id.ToString(), entry.EntityId);
        Assert.Equal("{\"price\":12.50}", entry.Before);
        Assert.Equal("{\"price\":20}", entry.After);
    }

    [Theory]
    [InlineData(false, AuditActions.ProductDeactivated)]
    [InlineData(true, AuditActions.ProductActivated)]
    public async Task StatusChange_AuditsTheNewStatus(bool isActive, string action)
    {
        var product = SeedProduct();
        if (isActive)
        {
            product.Deactivate();
        }

        await _useCase.ExecuteAsync(Unchanged(product) with { IsActive = isActive }, _actor);

        Assert.Equal(action, Assert.Single(_audit.Entries).Action);
    }

    [Fact]
    public async Task OtherFields_GoInOneEntryWithOnlyWhatChanged()
    {
        var product = SeedProduct();

        await _useCase.ExecuteAsync(Unchanged(product) with { Name = "Libreta", Description = null }, _actor);

        var entry = Assert.Single(_audit.Entries);
        Assert.Equal(AuditActions.ProductEdited, entry.Action);
        Assert.Equal("{\"name\":\"Cuaderno\",\"description\":\"Antes\"}", entry.Before);
        Assert.Equal("{\"name\":\"Libreta\",\"description\":null}", entry.After);
    }

    [Fact]
    public async Task PriceStatusAndData_AuditThreeEntries()
    {
        var product = SeedProduct();

        await _useCase.ExecuteAsync(Command(product.Id, _category.Id, isActive: false), _actor);

        Assert.Equal(
            [AuditActions.PriceChanged, AuditActions.ProductDeactivated, AuditActions.ProductEdited],
            _audit.Entries.Select(entry => entry.Action));
    }

    [Fact]
    public async Task NoChanges_DoesNotAudit()
    {
        var product = SeedProduct();

        var result = await _useCase.ExecuteAsync(Unchanged(product), _actor);

        Assert.True(result.IsSuccess);
        Assert.Empty(_audit.Entries);
    }

    [Fact]
    public async Task SkuConflictOnSave_ReturnsConflict()
    {
        var product = SeedProduct();
        _products.ThrowConflictOnSave = true;

        var result = await _useCase.ExecuteAsync(Command(product.Id, _category.Id), _actor);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
    }

    [Fact]
    public async Task ProductDeletedBeforeSave_ReturnsNotFound()
    {
        var product = SeedProduct();
        _products.ThrowNotFoundOnSave = true;

        var result = await _useCase.ExecuteAsync(Command(product.Id, _category.Id), _actor);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }
}
