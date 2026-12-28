using application.Common;
using application.Users.Commands;
using application.Users.Dtos;
using application.Users.UseCases;
using application.Users.Validators;

namespace UnitTests.Application;

public class LoginUseCaseTests
{
    private static readonly UserResponse Ana = new(Guid.NewGuid(), "ana@agora.test", "Ana");

    private readonly FakeUserAccounts _accounts = new() { ExistingUser = Ana, ValidPassword = "Clave#1" };
    private readonly FakeTokenGenerator _tokens = new();
    private readonly LoginUseCase _useCase;

    public LoginUseCaseTests()
    {
        _useCase = new LoginUseCase(_accounts, _tokens, new LoginCommandValidator());
    }

    [Fact]
    public async Task ValidCredentials_ReturnsTokenForThatUser()
    {
        var result = await _useCase.ExecuteAsync(new LoginCommand("  ana@agora.test ", "Clave#1"));

        Assert.True(result.IsSuccess);
        Assert.Equal($"token-{Ana.Id}", result.Value.AccessToken);
        Assert.Equal(FakeTokenGenerator.ExpiresAt, result.Value.ExpiresAt);
        Assert.Equal(Ana, _tokens.LastUser);
        Assert.Equal($"sello-{Ana.Id}", _tokens.LastSecurityStamp);
        Assert.Equal("ana@agora.test", _accounts.LastFindEmail);
    }

    [Fact]
    public async Task UserWithRoles_TokenReceivesThoseRoles()
    {
        _accounts.Roles = ["Admin"];

        var result = await _useCase.ExecuteAsync(new LoginCommand("ana@agora.test", "Clave#1"));

        Assert.True(result.IsSuccess);
        Assert.Equal(Ana.Id, _accounts.LastRolesUserId);
        Assert.Equal(["Admin"], _tokens.LastRoles);
    }

    [Fact]
    public async Task UserWithoutRoles_TokenReceivesEmptyRoles()
    {
        var result = await _useCase.ExecuteAsync(new LoginCommand("ana@agora.test", "Clave#1"));

        Assert.True(result.IsSuccess);
        Assert.NotNull(_tokens.LastRoles);
        Assert.Empty(_tokens.LastRoles);
    }

    [Fact]
    public async Task PasswordIsNotTrimmed()
    {
        _accounts.ValidPassword = " Clave#1 ";

        var withSpaces = await _useCase.ExecuteAsync(new LoginCommand("ana@agora.test", " Clave#1 "));
        var trimmed = await _useCase.ExecuteAsync(new LoginCommand("ana@agora.test", "Clave#1"));

        Assert.True(withSpaces.IsSuccess);
        Assert.False(trimmed.IsSuccess);
    }

    [Theory]
    [InlineData("ana@agora.test", "Incorrecta#1")]
    [InlineData("nadie@agora.test", "Clave#1")]
    public async Task WrongEmailOrPassword_ReturnsSameUnauthorizedError(string email, string password)
    {
        var result = await _useCase.ExecuteAsync(new LoginCommand(email, password));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Unauthorized, result.Error!.Type);
        Assert.Equal("Email o contraseña incorrectos.", result.Error.Message);
        Assert.Null(_tokens.LastUser);
        Assert.Null(_accounts.LastRolesUserId);
    }

    [Fact]
    public async Task BlankFields_ReturnValidationErrorsWithoutCallingAccounts()
    {
        var result = await _useCase.ExecuteAsync(new LoginCommand(" ", ""));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Contains(nameof(LoginCommand.Email), result.Error.ValidationErrors!.Keys);
        Assert.Contains(nameof(LoginCommand.Password), result.Error.ValidationErrors.Keys);
        Assert.Equal(0, _accounts.Calls);
    }
}
