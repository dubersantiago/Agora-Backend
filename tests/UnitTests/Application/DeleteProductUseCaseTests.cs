using application.Common;
using application.Products.UseCases;
using domain.Products;

namespace UnitTests.Application;

public class DeleteProductUseCaseTests
{
    private readonly FakeProductRepository _repository = new();
    private readonly DeleteProductUseCase _useCase;

    public DeleteProductUseCaseTests()
    {
        _useCase = new DeleteProductUseCase(_repository);
    }

    [Fact]
    public async Task ExistingProduct_IsRemovedAndSaved()
    {
        var product = Product.Create("Cuaderno", "CUA-001", 1m, null, null, Guid.NewGuid());
        _repository.Seed(product);

        var result = await _useCase.ExecuteAsync(product.Id);

        Assert.True(result.IsSuccess);
        Assert.Empty(_repository.Stored);
        Assert.Equal(1, _repository.SaveChangesCalls);
    }

    [Fact]
    public async Task UnknownProduct_ReturnsNotFound()
    {
        var id = Guid.NewGuid();

        var result = await _useCase.ExecuteAsync(id);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Contains(id.ToString(), result.Error.Message);
        Assert.Equal(0, _repository.SaveChangesCalls);
    }

    [Fact]
    public async Task ProductDeletedByAnotherRequestBeforeSave_ReturnsNotFound()
    {
        var product = Product.Create("Cuaderno", "CUA-001", 1m, null, null, Guid.NewGuid());
        _repository.Seed(product);
        _repository.ThrowNotFoundOnSave = true;

        var result = await _useCase.ExecuteAsync(product.Id);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }
}
