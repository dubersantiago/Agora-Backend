using application.Common;
using application.Users.Commands;
using application.Users.UseCases;
using application.Users.Validators;

namespace UnitTests.Application;

public class RegisterUserUseCaseTests
{
    private readonly FakeUserAccounts _accounts = new();
    private readonly Actor _actor = new(Guid.NewGuid(), "admin@agora.test");
    private readonly RegisterUserUseCase _useCase;

    public RegisterUserUseCaseTests()
    {
        _useCase = new RegisterUserUseCase(_accounts, new RegisterUserCommandValidator());
    }

    [Fact]
    public async Task ValidCommand_CreatesUserWithTrimmedDataAndReturnsIt()
    {
        var result = await _useCase.ExecuteAsync(
            new RegisterUserCommand("  ana@agora.test  ", " Clave#1 ", "  Ana Pérez  "), _actor);

        Assert.True(result.IsSuccess);
        Assert.Equal("ana@agora.test", result.Value.Email);
        Assert.Equal("Ana Pérez", result.Value.FullName);
        // La contraseña no se recorta.
        Assert.Equal(("ana@agora.test", " Clave#1 ", "Ana Pérez"), _accounts.LastCreate);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BlankFullName_IsSentAsNull(string? fullName)
    {
        var result = await _useCase.ExecuteAsync(new RegisterUserCommand("ana@agora.test", "Clave#1", fullName), _actor);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.FullName);
        Assert.Null(_accounts.LastCreate!.Value.FullName);
    }

    [Theory]
    [InlineData(null, "Cajero")]
    [InlineData("  ", "Cajero")]
    [InlineData("Cajero", "Cajero")]
    [InlineData(" Admin ", "Admin")]
    public async Task Role_IsSentToAccountsWithCashierAsDefault(string? role, string expected)
    {
        var result = await _useCase.ExecuteAsync(new RegisterUserCommand("ana@agora.test", "Clave#1", null, role), _actor);

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, _accounts.LastCreateRole);
        Assert.Equal(_actor, _accounts.LastCreateActor);
    }

    [Fact]
    public async Task InvalidCommand_ReturnsValidationErrorsWithoutCallingAccounts()
    {
        var command = new RegisterUserCommand("no-es-email", "", new string('a', UserRules.FullNameMaxLength + 1));

        var result = await _useCase.ExecuteAsync(command, _actor);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.NotNull(result.Error.ValidationErrors);
        Assert.Contains(nameof(RegisterUserCommand.Email), result.Error.ValidationErrors.Keys);
        Assert.Contains(nameof(RegisterUserCommand.Password), result.Error.ValidationErrors.Keys);
        Assert.Contains(nameof(RegisterUserCommand.FullName), result.Error.ValidationErrors.Keys);
        Assert.Equal(0, _accounts.Calls);
    }

    [Fact]
    public async Task AccountsConflict_IsReturnedUnchanged()
    {
        _accounts.CreateError = Error.Conflict("Ya existe un usuario con ese email.");

        var result = await _useCase.ExecuteAsync(new RegisterUserCommand("ana@agora.test", "Clave#1", null), _actor);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
    }

    [Fact]
    public async Task AccountsValidationError_IsReturnedUnchanged()
    {
        _accounts.CreateError = Error.Validation(new Dictionary<string, string[]>
        {
            ["Password"] = ["La contraseña debe tener al menos una mayúscula."],
        });

        var result = await _useCase.ExecuteAsync(new RegisterUserCommand("ana@agora.test", "clave#1", null), _actor);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Contains("Password", result.Error.ValidationErrors!.Keys);
    }
}
