using application.Common;
using application.Users;
using application.Users.Commands;
using application.Users.UseCases;
using application.Users.Validators;

namespace UnitTests.Application;

public sealed class ChangeUserRoleUseCaseTests
{
    private readonly FakeUserAccounts _accounts = new();
    private readonly Actor _actor = new(Guid.NewGuid(), "admin@agora.test");

    private Task<Result> ExecuteAsync(Guid userId, string? role) =>
        new ChangeUserRoleUseCase(_accounts, new ChangeUserRoleCommandValidator())
            .ExecuteAsync(new ChangeUserRoleCommand(userId, role), _actor);

    [Theory]
    [InlineData(UserRoles.Admin, UserRoles.Admin)]
    [InlineData(" Cajero ", UserRoles.Cashier)]
    public async Task OtherUser_ChangesTheRole(string role, string expected)
    {
        var userId = Guid.NewGuid();

        var result = await ExecuteAsync(userId, role);

        Assert.True(result.IsSuccess);
        Assert.Equal((userId, expected, _actor), _accounts.LastSetRole);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("Cliente")]
    public async Task InvalidRole_IsAValidationError(string? role)
    {
        var result = await ExecuteAsync(Guid.NewGuid(), role);

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Contains("Role", result.Error.ValidationErrors!.Keys);
        Assert.Equal(0, _accounts.Calls);
    }

    [Fact]
    public async Task ChangingOwnRole_IsRejected()
    {
        var result = await ExecuteAsync(_actor.Id, UserRoles.Cashier);

        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal(0, _accounts.Calls);
    }
}
