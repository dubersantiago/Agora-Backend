using application.Categories.UseCases;
using application.Common;
using domain.Categories;

namespace UnitTests.Application;

public class DeleteCategoryUseCaseTests
{
    private readonly FakeCategoryRepository _repository = new();
    private readonly DeleteCategoryUseCase _useCase;

    public DeleteCategoryUseCaseTests()
    {
        _useCase = new DeleteCategoryUseCase(_repository);
    }

    [Fact]
    public async Task ExistingCategory_RemovesAndSaves()
    {
        var category = Category.Create("Libros", null);
        _repository.Seed(category);

        var result = await _useCase.ExecuteAsync(category.Id);

        Assert.True(result.IsSuccess);
        Assert.Empty(_repository.Stored);
        Assert.Equal(1, _repository.SaveChangesCalls);
    }

    [Fact]
    public async Task CategoryDeletedBeforeSave_ReturnsNotFound()
    {
        var category = Category.Create("Libros", null);
        _repository.Seed(category);
        _repository.ThrowNotFoundOnSave = true;

        var result = await _useCase.ExecuteAsync(category.Id);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task CategoryWithProducts_ReturnsConflict()
    {
        var category = Category.Create("Libros", null);
        _repository.Seed(category);
        _repository.ThrowInUseOnSave = true;

        var result = await _useCase.ExecuteAsync(category.Id);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal("No se puede eliminar la categoría porque tiene productos asociados.", result.Error.Message);
    }

    [Fact]
    public async Task MissingCategory_ReturnsNotFound()
    {
        var result = await _useCase.ExecuteAsync(Guid.NewGuid());

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Equal(0, _repository.SaveChangesCalls);
    }
}
