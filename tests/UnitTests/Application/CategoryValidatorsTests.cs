using application.Categories.Commands;
using application.Categories.Validators;
using domain.Categories;

namespace UnitTests.Application;

public class CategoryValidatorsTests
{
    private readonly CreateCategoryCommandValidator _createValidator = new();
    private readonly UpdateCategoryCommandValidator _updateValidator = new();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_BlankName_IsInvalid(string? name)
    {
        var result = _createValidator.Validate(new CreateCategoryCommand(name!, null, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateCategoryCommand.Name));
    }

    [Fact]
    public void Create_NameLongerThanMax_IsInvalid()
    {
        var name = new string('a', Category.NameMaxLength + 1);

        var result = _createValidator.Validate(new CreateCategoryCommand(name, null, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateCategoryCommand.Name));
    }

    [Fact]
    public void Create_NameAtMaxWithSurroundingSpaces_IsValid()
    {
        var name = $"  {new string('a', Category.NameMaxLength)}  ";

        var result = _createValidator.Validate(new CreateCategoryCommand(name, null, null));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Create_DescriptionLongerThanMax_IsInvalid()
    {
        var description = new string('a', Category.DescriptionMaxLength + 1);

        var result = _createValidator.Validate(new CreateCategoryCommand("Libros", description, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateCategoryCommand.Description));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(true)]
    [InlineData(false)]
    public void Create_IsActiveIsOptional(bool? isActive)
    {
        var result = _createValidator.Validate(new CreateCategoryCommand("Libros", null, isActive));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Update_ValidRequest_IsValid()
    {
        var result = _updateValidator.Validate(new UpdateCategoryCommand(Guid.NewGuid(), "Libros", "Textos", false));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Update_MissingIsActive_IsInvalid()
    {
        var result = _updateValidator.Validate(new UpdateCategoryCommand(Guid.NewGuid(), "Libros", null, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(UpdateCategoryCommand.IsActive));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Update_BlankName_IsInvalid(string? name)
    {
        var result = _updateValidator.Validate(new UpdateCategoryCommand(Guid.NewGuid(), name!, null, true));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(UpdateCategoryCommand.Name));
    }

    [Fact]
    public void Update_DescriptionLongerThanMax_IsInvalid()
    {
        var description = new string('a', Category.DescriptionMaxLength + 1);

        var result = _updateValidator.Validate(new UpdateCategoryCommand(Guid.NewGuid(), "Libros", description, true));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(UpdateCategoryCommand.Description));
    }
}
