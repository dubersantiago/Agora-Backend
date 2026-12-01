using application.Categories.UseCases;
using domain.Categories;

namespace UnitTests.Application;

public class ListCategoriesUseCaseTests
{
    private readonly FakeCategoryRepository _repository = new();
    private readonly ListCategoriesUseCase _useCase;

    public ListCategoriesUseCaseTests()
    {
        _useCase = new ListCategoriesUseCase(_repository);
        var inactive = Category.Create("Música", null);
        inactive.Deactivate();
        _repository.Seed(Category.Create("Libros", null), inactive);
    }

    [Fact]
    public async Task WithoutFilter_ReturnsAll()
    {
        var result = await _useCase.ExecuteAsync(isActive: null);

        Assert.Equal(2, result.Count);
    }

    [Theory]
    [InlineData(true, "Libros")]
    [InlineData(false, "Música")]
    public async Task WithIsActiveFilter_ReturnsOnlyMatching(bool isActive, string expectedName)
    {
        var result = await _useCase.ExecuteAsync(isActive);

        var category = Assert.Single(result);
        Assert.Equal(expectedName, category.Name);
        Assert.Equal(isActive, category.IsActive);
    }
}
