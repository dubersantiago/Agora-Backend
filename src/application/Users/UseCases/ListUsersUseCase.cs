using application.Users.Dtos;

namespace application.Users.UseCases;

public sealed class ListUsersUseCase(IUserAccounts accounts)
{
    public Task<IReadOnlyList<UserListItemResponse>> ExecuteAsync(CancellationToken cancellationToken = default) =>
        accounts.ListAsync(cancellationToken);
}
