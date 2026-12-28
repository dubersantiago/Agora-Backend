using application.Common;
using application.Products.UseCases;
using domain.Audit;
using domain.Products;

namespace UnitTests.Application;

public class DeleteProductUseCaseTests
{
    private readonly FakeProductRepository _repository = new();
    private readonly FakeAuditRepository _audit = new();
    private readonly Actor _actor = new(Guid.NewGuid(), "admin@agora.test");
    private readonly DeleteProductUseCase _useCase;

    public DeleteProductUseCaseTests()
    {
        _useCase = new DeleteProductUseCase(_repository, _audit);
    }

    [Fact]
    public async Task ExistingProduct_IsRemovedAndSaved()
    {
        var product = Product.Create("Cuaderno", "CUA-001", 1m, null, null, Guid.NewGuid());
        _repository.Seed(product);

        var result = await _useCase.ExecuteAsync(product.Id, _actor);

        Assert.True(result.IsSuccess);
        Assert.Empty(_repository.Stored);
        Assert.Equal(1, _repository.SaveChangesCalls);
        var entry = Assert.Single(_audit.Entries);
        Assert.Equal(AuditActions.ProductDeleted, entry.Action);
        Assert.Equal(_actor.Email, entry.UserName);
        Assert.Equal(product.Id.ToString(), entry.EntityId);
        Assert.Contains("\"sku\":\"CUA-001\"", entry.Before);
        Assert.Null(entry.After);
    }

    [Fact]
    public async Task UnknownProduct_ReturnsNotFound()
    {
        var id = Guid.NewGuid();

        var result = await _useCase.ExecuteAsync(id, _actor);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Contains(id.ToString(), result.Error.Message);
        Assert.Equal(0, _repository.SaveChangesCalls);
        Assert.Empty(_audit.Entries);
    }

    [Fact]
    public async Task ProductDeletedByAnotherRequestBeforeSave_ReturnsNotFound()
    {
        var product = Product.Create("Cuaderno", "CUA-001", 1m, null, null, Guid.NewGuid());
        _repository.Seed(product);
        _repository.ThrowNotFoundOnSave = true;

        var result = await _useCase.ExecuteAsync(product.Id, _actor);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }
}
