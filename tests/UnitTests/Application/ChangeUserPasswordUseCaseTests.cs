using application.Common;
using application.Users.Commands;
using application.Users.UseCases;
using application.Users.Validators;

namespace UnitTests.Application;

public sealed class ChangeUserPasswordUseCaseTests
{
    private readonly FakeUserAccounts _accounts = new();
    private readonly Actor _actor = new(Guid.NewGuid(), "admin@agora.test");

    private Task<Result> ExecuteAsync(Guid userId, string? password) =>
        new ChangeUserPasswordUseCase(_accounts, new ChangeUserPasswordCommandValidator())
            .ExecuteAsync(new ChangeUserPasswordCommand(userId, password), _actor);

    [Fact]
    public async Task Password_IsPassedUntouched()
    {
        var userId = Guid.NewGuid();

        var result = await ExecuteAsync(userId, " Nueva#1 ");

        Assert.True(result.IsSuccess);
        Assert.Equal((userId, " Nueva#1 ", _actor), _accounts.LastSetPassword);
    }

    [Fact]
    public async Task OwnPassword_CanBeChanged()
    {
        Assert.True((await ExecuteAsync(_actor.Id, "Nueva#1")).IsSuccess);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task MissingPassword_IsAValidationError(string? password)
    {
        var result = await ExecuteAsync(Guid.NewGuid(), password);

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Contains("Password", result.Error.ValidationErrors!.Keys);
        Assert.Equal(0, _accounts.Calls);
    }
}
