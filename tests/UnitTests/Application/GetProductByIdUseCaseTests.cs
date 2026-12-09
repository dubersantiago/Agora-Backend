using application.Common;
using application.Products.UseCases;
using domain.Products;

namespace UnitTests.Application;

public class GetProductByIdUseCaseTests
{
    private readonly FakeProductRepository _repository = new();
    private readonly GetProductByIdUseCase _useCase;

    public GetProductByIdUseCaseTests()
    {
        _useCase = new GetProductByIdUseCase(_repository);
    }

    [Fact]
    public async Task ExistingProduct_ReturnsItsData()
    {
        var categoryId = Guid.NewGuid();
        var product = Product.Create("Cuaderno", "CUA-001", 12.50m, "Con rayas", "7501", categoryId);
        _repository.Seed(product);

        var result = await _useCase.ExecuteAsync(product.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal(product.Id, result.Value.Id);
        Assert.Equal("Cuaderno", result.Value.Name);
        Assert.Equal("CUA-001", result.Value.Sku);
        Assert.Equal(12.50m, result.Value.Price);
        Assert.Equal("Con rayas", result.Value.Description);
        Assert.Equal("7501", result.Value.Barcode);
        Assert.Equal(categoryId, result.Value.CategoryId);
        Assert.True(result.Value.IsActive);
        Assert.Equal(product.CreatedAt, result.Value.CreatedAt);
        Assert.Null(result.Value.UpdatedAt);
    }

    [Fact]
    public async Task UnknownProduct_ReturnsNotFound()
    {
        var id = Guid.NewGuid();

        var result = await _useCase.ExecuteAsync(id);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Contains(id.ToString(), result.Error.Message);
    }
}
