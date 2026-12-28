using application.Users.Commands;
using application.Users.Validators;

namespace UnitTests.Application;

public class RegisterUserCommandValidatorTests
{
    private readonly RegisterUserCommandValidator _validator = new();

    [Fact]
    public void ValidCommand_IsValid()
    {
        var result = _validator.Validate(new RegisterUserCommand("ana@agora.test", "Clave#1", "Ana"));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ana")]
    [InlineData("@agora.test")]
    public void InvalidEmail_IsInvalid(string? email)
    {
        var result = _validator.Validate(new RegisterUserCommand(email!, "Clave#1", null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegisterUserCommand.Email));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankEmail_ReportsOnlyRequiredMessage(string email)
    {
        var result = _validator.Validate(new RegisterUserCommand(email, "Clave#1", null));

        var error = Assert.Single(result.Errors, error => error.PropertyName == nameof(RegisterUserCommand.Email));
        Assert.Equal("El email es obligatorio.", error.ErrorMessage);
    }

    [Fact]
    public void EmailLongerThanMax_IsInvalid()
    {
        var email = new string('a', UserRules.EmailMaxLength) + "@agora.test";

        var result = _validator.Validate(new RegisterUserCommand(email, "Clave#1", null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegisterUserCommand.Email));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void MissingPassword_IsInvalid(string? password)
    {
        var result = _validator.Validate(new RegisterUserCommand("ana@agora.test", password!, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegisterUserCommand.Password));
    }

    [Fact]
    public void FullNameLongerThanMax_IsInvalid()
    {
        var fullName = new string('a', UserRules.FullNameMaxLength + 1);

        var result = _validator.Validate(new RegisterUserCommand("ana@agora.test", "Clave#1", fullName));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegisterUserCommand.FullName));
    }

    [Fact]
    public void FullNameAtMaxWithSurroundingSpaces_IsValid()
    {
        var fullName = $"  {new string('a', UserRules.FullNameMaxLength)}  ";

        var result = _validator.Validate(new RegisterUserCommand("ana@agora.test", "Clave#1", fullName));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("Cliente")]
    [InlineData("cajero")]
    public void UnknownRole_IsInvalid(string role)
    {
        var result = _validator.Validate(new RegisterUserCommand("ana@agora.test", "Clave#1", null, role));

        var error = Assert.Single(result.Errors);
        Assert.Equal(nameof(RegisterUserCommand.Role), error.PropertyName);
    }
}
