using application.Categories.Commands;
using application.Categories.UseCases;
using application.Categories.Validators;
using application.Common;
using domain.Categories;

namespace UnitTests.Application;

public class UpdateCategoryUseCaseTests
{
    private readonly FakeCategoryRepository _repository = new();
    private readonly UpdateCategoryUseCase _useCase;

    public UpdateCategoryUseCaseTests()
    {
        _useCase = new UpdateCategoryUseCase(_repository, new UpdateCategoryCommandValidator());
    }

    [Fact]
    public async Task ValidCommand_ChangesDataAndSaves()
    {
        var category = Category.Create("Libros", "Antes");
        _repository.Seed(category);

        var result = await _useCase.ExecuteAsync(
            new UpdateCategoryCommand(category.Id, "  Música  ", "Después", false));

        Assert.True(result.IsSuccess);
        Assert.Equal("Música", result.Value.Name);
        Assert.Equal("Después", result.Value.Description);
        Assert.False(result.Value.IsActive);
        Assert.NotNull(result.Value.UpdatedAt);
        Assert.Equal(1, _repository.SaveChangesCalls);
    }

    [Fact]
    public async Task ReactivatesInactiveCategory()
    {
        var category = Category.Create("Libros", null);
        category.Deactivate();
        _repository.Seed(category);

        var result = await _useCase.ExecuteAsync(new UpdateCategoryCommand(category.Id, "Libros", null, true));

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.IsActive);
    }

    [Theory]
    [InlineData("Libros")]
    [InlineData("LIBROS")]
    public async Task OwnName_IsNotDuplicate(string name)
    {
        var category = Category.Create("Libros", null);
        _repository.Seed(category);

        var result = await _useCase.ExecuteAsync(new UpdateCategoryCommand(category.Id, name, "Nueva", true));

        Assert.True(result.IsSuccess);
        Assert.Equal(name, result.Value.Name);
    }

    [Fact]
    public async Task NameOfAnotherCategory_ReturnsConflictAndKeepsData()
    {
        var books = Category.Create("Libros", null);
        var music = Category.Create("Música", null);
        _repository.Seed(books, music);

        var result = await _useCase.ExecuteAsync(new UpdateCategoryCommand(music.Id, "libros", null, true));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal("Música", music.Name);
        Assert.Equal(0, _repository.SaveChangesCalls);
    }

    [Fact]
    public async Task SaveHitsUniqueIndex_ReturnsConflict()
    {
        var category = Category.Create("Libros", null);
        _repository.Seed(category);
        _repository.ThrowConflictOnSave = true;

        var result = await _useCase.ExecuteAsync(new UpdateCategoryCommand(category.Id, "Música", null, true));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
    }

    [Fact]
    public async Task CategoryDeletedBeforeSave_ReturnsNotFound()
    {
        var category = Category.Create("Libros", null);
        _repository.Seed(category);
        _repository.ThrowNotFoundOnSave = true;

        var result = await _useCase.ExecuteAsync(new UpdateCategoryCommand(category.Id, "Música", null, true));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task MissingCategory_ReturnsNotFound()
    {
        var result = await _useCase.ExecuteAsync(new UpdateCategoryCommand(Guid.NewGuid(), "Libros", null, true));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Equal(0, _repository.SaveChangesCalls);
    }

    [Fact]
    public async Task InvalidCommand_ReturnsValidationErrorsWithoutCallingRepository()
    {
        var command = new UpdateCategoryCommand(
            Guid.NewGuid(),
            new string('a', Category.NameMaxLength + 1),
            null,
            null);

        var result = await _useCase.ExecuteAsync(command);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.NotNull(result.Error.ValidationErrors);
        Assert.Contains(nameof(UpdateCategoryCommand.Name), result.Error.ValidationErrors.Keys);
        Assert.Contains(nameof(UpdateCategoryCommand.IsActive), result.Error.ValidationErrors.Keys);
        Assert.Equal(0, _repository.Calls);
    }
}
