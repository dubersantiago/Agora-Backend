using application.Common;
using application.Users.Dtos;
using domain.Audit;
using infrastructure.Identity;
using infrastructure.Persistence;
using infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrationTests.Users;

/// <summary>Cambio de clave (BE-03), con Identity sobre SQLite en memoria.</summary>
public sealed class UserPasswordTests : IAsyncLifetime
{
    private const string Email = "ana@agora.test";
    private const string OldPassword = "Clave#1";
    private const string NewPassword = "Nueva#2";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly Actor _actor = new(Guid.NewGuid(), "admin@agora.test");
    private readonly ServiceProvider _services;

    private Guid _userId;

    public UserPasswordTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AgoraDbContext>(options => options.UseSqlite(_connection));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AgoraDbContext>();
        _services = services.BuildServiceProvider();
    }

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        using var scope = _services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AgoraDbContext>().Database.EnsureCreatedAsync();
        var user = new ApplicationUser { UserName = Email, Email = Email };
        await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().CreateAsync(user, OldPassword);
        _userId = user.Id;
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private async Task<T> WithAccountsAsync<T>(Func<UserAccounts, AgoraDbContext, Task<T>> action)
    {
        using var scope = _services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AgoraDbContext>();
        var accounts = new UserAccounts(
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
            context,
            new AuditRepository(context));
        return await action(accounts, context);
    }

    private Task<Result> SetPasswordAsync(Guid userId, string password) => WithAccountsAsync((accounts, _) =>
        accounts.SetPasswordAsync(userId, password, _actor, default));

    private Task<UserResponse?> LoginAsync(string password) => WithAccountsAsync((accounts, _) =>
        accounts.FindByCredentialsAsync(Email, password, default));

    private Task<(string Stamp, List<AuditEntry> Entries)> ReadAsync() => WithAccountsAsync(async (_, context) =>
        ((await context.Users.SingleAsync()).SecurityStamp!, await context.AuditEntries.ToListAsync()));

    [Fact]
    public async Task NewPassword_ReplacesTheOldOneAndIsAuditedWithoutIt()
    {
        var original = await ReadAsync();

        Assert.True((await SetPasswordAsync(_userId, NewPassword)).IsSuccess);

        Assert.NotNull(await LoginAsync(NewPassword));
        Assert.Null(await LoginAsync(OldPassword));
        var (stamp, entries) = await ReadAsync();
        Assert.NotEqual(original.Stamp, stamp);
        var entry = Assert.Single(entries);
        Assert.Equal(AuditActions.PasswordChanged, entry.Action);
        Assert.Equal(_actor.Id, entry.UserId);
        Assert.Equal("Usuario", entry.EntityType);
        Assert.Equal(_userId.ToString(), entry.EntityId);
        Assert.Null(entry.Before);
        Assert.Null(entry.After);
        Assert.Null(entry.Reason);
    }

    [Fact]
    public async Task WeakPassword_KeepsTheOldOne()
    {
        var original = await ReadAsync();

        var result = await SetPasswordAsync(_userId, "x");

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal(["Password"], result.Error.ValidationErrors!.Keys);
        Assert.NotNull(await LoginAsync(OldPassword));
        var (stamp, entries) = await ReadAsync();
        Assert.Equal(original.Stamp, stamp);
        Assert.Empty(entries);
    }

    [Fact]
    public async Task UnknownUser_IsNotFound()
    {
        var result = await SetPasswordAsync(Guid.NewGuid(), NewPassword);

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Empty((await ReadAsync()).Entries);
    }

    [Fact]
    public async Task FailedEntry_KeepsTheOldPassword()
    {
        using (var command = _connection.CreateCommand())
        {
            command.CommandText =
                "CREATE TRIGGER Fail BEFORE INSERT ON AuditEntries BEGIN SELECT RAISE(ABORT, 'fallo'); END";
            command.ExecuteNonQuery();
        }

        await Assert.ThrowsAsync<DbUpdateException>(() => SetPasswordAsync(_userId, NewPassword));

        Assert.NotNull(await LoginAsync(OldPassword));
    }
}
