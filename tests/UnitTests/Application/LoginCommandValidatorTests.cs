using application.Users.Commands;
using application.Users.Validators;

namespace UnitTests.Application;

public class LoginCommandValidatorTests
{
    private readonly LoginCommandValidator _validator = new();

    [Fact]
    public void FilledFields_AreValid()
    {
        var result = _validator.Validate(new LoginCommand("ana@agora.test", "Clave#1"));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankEmail_IsInvalid(string? email)
    {
        var result = _validator.Validate(new LoginCommand(email!, "Clave#1"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(LoginCommand.Email));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void MissingPassword_IsInvalid(string? password)
    {
        var result = _validator.Validate(new LoginCommand("ana@agora.test", password!));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(LoginCommand.Password));
    }
}
