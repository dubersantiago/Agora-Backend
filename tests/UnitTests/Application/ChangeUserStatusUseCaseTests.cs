using application.Common;
using application.Users.Commands;
using application.Users.UseCases;
using application.Users.Validators;

namespace UnitTests.Application;

public sealed class ChangeUserStatusUseCaseTests
{
    private readonly FakeUserAccounts _accounts = new();
    private readonly Actor _actor = new(Guid.NewGuid(), "admin@agora.test");

    private Task<Result> ExecuteAsync(Guid userId, bool? isActive) =>
        new ChangeUserStatusUseCase(_accounts, new ChangeUserStatusCommandValidator())
            .ExecuteAsync(new ChangeUserStatusCommand(userId, isActive), _actor);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OtherUser_ChangesTheStatus(bool isActive)
    {
        var userId = Guid.NewGuid();

        var result = await ExecuteAsync(userId, isActive);

        Assert.True(result.IsSuccess);
        Assert.Equal((userId, isActive, _actor), _accounts.LastSetActive);
    }

    [Fact]
    public async Task MissingStatus_IsAValidationError()
    {
        var result = await ExecuteAsync(Guid.NewGuid(), null);

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Contains("IsActive", result.Error.ValidationErrors!.Keys);
        Assert.Equal(0, _accounts.Calls);
    }

    [Fact]
    public async Task DeactivatingOneself_IsRejected()
    {
        var result = await ExecuteAsync(_actor.Id, false);

        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal(0, _accounts.Calls);
    }
}
