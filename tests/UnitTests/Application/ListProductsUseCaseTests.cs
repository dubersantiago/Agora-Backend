using application.Products.UseCases;
using domain.Products;

namespace UnitTests.Application;

public class ListProductsUseCaseTests
{
    private readonly FakeProductRepository _repository = new();
    private readonly ListProductsUseCase _useCase;

    public ListProductsUseCaseTests()
    {
        _useCase = new ListProductsUseCase(_repository);
        var inactive = Product.Create("Libreta", "LIB-001", 1m, null, null, Guid.NewGuid());
        inactive.Deactivate();
        _repository.Seed(Product.Create("Cuaderno", "CUA-001", 1m, null, null, Guid.NewGuid()), inactive);
    }

    [Fact]
    public async Task WithoutFilter_ReturnsAll()
    {
        var result = await _useCase.ExecuteAsync(null);

        Assert.Equal(2, result.Count);
    }

    [Theory]
    [InlineData(true, "Cuaderno")]
    [InlineData(false, "Libreta")]
    public async Task WithFilter_ReturnsOnlyThatState(bool isActive, string expectedName)
    {
        var result = await _useCase.ExecuteAsync(isActive);

        Assert.Equal([expectedName], result.Select(product => product.Name));
        Assert.All(result, product => Assert.Equal(isActive, product.IsActive));
    }

    [Fact]
    public async Task EmptyRepository_ReturnsEmptyList()
    {
        var useCase = new ListProductsUseCase(new FakeProductRepository());

        Assert.Empty(await useCase.ExecuteAsync(null));
    }
}
