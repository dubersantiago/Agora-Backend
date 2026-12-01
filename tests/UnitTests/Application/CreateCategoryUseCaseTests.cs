using application.Categories.Commands;
using application.Categories.UseCases;
using application.Categories.Validators;
using application.Common;
using domain.Categories;

namespace UnitTests.Application;

public class CreateCategoryUseCaseTests
{
    private readonly FakeCategoryRepository _repository = new();
    private readonly CreateCategoryUseCase _useCase;

    public CreateCategoryUseCaseTests()
    {
        _useCase = new CreateCategoryUseCase(_repository, new CreateCategoryCommandValidator());
    }

    [Fact]
    public async Task ValidCommand_SavesAndReturnsCategory()
    {
        var result = await _useCase.ExecuteAsync(new CreateCategoryCommand("  Libros  ", "Textos", null));

        Assert.True(result.IsSuccess);
        Assert.Equal("Libros", result.Value.Name);
        Assert.Equal("Textos", result.Value.Description);
        Assert.True(result.Value.IsActive);
        var stored = Assert.Single(_repository.Stored);
        Assert.Equal(result.Value.Id, stored.Id);
        Assert.Equal(1, _repository.SaveChangesCalls);
    }

    [Fact]
    public async Task IsActiveFalse_CreatesInactive()
    {
        var result = await _useCase.ExecuteAsync(new CreateCategoryCommand("Libros", null, false));

        Assert.True(result.IsSuccess);
        Assert.False(result.Value.IsActive);
    }

    [Theory]
    [InlineData("LIBROS")]
    [InlineData("  libros ")]
    [InlineData("Líbros")]
    public async Task ExistingName_ReturnsConflict(string name)
    {
        _repository.Seed(Category.Create("Libros", null));

        var result = await _useCase.ExecuteAsync(new CreateCategoryCommand(name, null, null));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Single(_repository.Stored);
        Assert.Equal(0, _repository.SaveChangesCalls);
    }

    [Fact]
    public async Task SaveHitsUniqueIndex_ReturnsConflict()
    {
        _repository.ThrowConflictOnSave = true;

        var result = await _useCase.ExecuteAsync(new CreateCategoryCommand("Libros", null, null));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
    }

    [Fact]
    public async Task InvalidCommand_ReturnsValidationErrorsWithoutCallingRepository()
    {
        var command = new CreateCategoryCommand("   ", new string('a', Category.DescriptionMaxLength + 1), null);

        var result = await _useCase.ExecuteAsync(command);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.NotNull(result.Error.ValidationErrors);
        Assert.Contains(nameof(CreateCategoryCommand.Name), result.Error.ValidationErrors.Keys);
        Assert.Contains(nameof(CreateCategoryCommand.Description), result.Error.ValidationErrors.Keys);
        Assert.Equal(0, _repository.Calls);
    }
}
