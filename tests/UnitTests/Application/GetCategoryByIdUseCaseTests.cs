using application.Categories.UseCases;
using application.Common;
using domain.Categories;

namespace UnitTests.Application;

public class GetCategoryByIdUseCaseTests
{
    private readonly FakeCategoryRepository _repository = new();
    private readonly GetCategoryByIdUseCase _useCase;

    public GetCategoryByIdUseCaseTests()
    {
        _useCase = new GetCategoryByIdUseCase(_repository);
    }

    [Fact]
    public async Task ExistingCategory_ReturnsIt()
    {
        var category = Category.Create("Libros", "Textos");
        _repository.Seed(category);

        var result = await _useCase.ExecuteAsync(category.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal(category.Id, result.Value.Id);
        Assert.Equal("Libros", result.Value.Name);
        Assert.Equal("Textos", result.Value.Description);
        Assert.Equal(category.CreatedAt, result.Value.CreatedAt);
        Assert.Null(result.Value.UpdatedAt);
    }

    [Fact]
    public async Task MissingCategory_ReturnsNotFound()
    {
        var result = await _useCase.ExecuteAsync(Guid.NewGuid());

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }
}
