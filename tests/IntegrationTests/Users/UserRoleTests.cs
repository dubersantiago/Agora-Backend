using application.Common;
using domain.Audit;
using infrastructure.Identity;
using infrastructure.Persistence;
using infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrationTests.Users;

/// <summary>Cambio de rol (BE-03), con Identity sobre SQLite en memoria.</summary>
public sealed class UserRoleTests : IAsyncLifetime
{
    private const string Email = "ana@agora.test";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly Actor _actor = new(Guid.NewGuid(), "admin@agora.test");
    private readonly ServiceProvider _services;

    private Guid _userId;

    public UserRoleTests()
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
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        await roles.CreateAsync(new IdentityRole<Guid>(AppRoles.Admin));
        await roles.CreateAsync(new IdentityRole<Guid>(AppRoles.Cashier));
        var user = new ApplicationUser { UserName = Email, Email = Email };
        await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().CreateAsync(user, "Clave#1");
        _userId = user.Id;
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private async Task<T> WithUsersAsync<T>(Func<UserManager<ApplicationUser>, AgoraDbContext, Task<T>> action)
    {
        using var scope = _services.CreateScope();
        return await action(
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
            scope.ServiceProvider.GetRequiredService<AgoraDbContext>());
    }

    private Task<Result> SetRoleAsync(Guid userId, string role) => WithUsersAsync((users, context) =>
        new UserAccounts(users, context, new AuditRepository(context)).SetRoleAsync(userId, role, _actor, default));

    private Task<IdentityResult> GiveRoleAsync(string role) => WithUsersAsync(async (users, _) =>
        await users.AddToRoleAsync((await users.FindByIdAsync(_userId.ToString()))!, role));

    private Task<(IList<string> Roles, string Stamp, List<AuditEntry> Entries)> ReadAsync() =>
        WithUsersAsync(async (users, context) =>
        {
            var user = (await users.FindByIdAsync(_userId.ToString()))!;
            return (await users.GetRolesAsync(user), user.SecurityStamp!, await context.AuditEntries.ToListAsync());
        });

    [Fact]
    public async Task NewRole_ReplacesThePreviousOneAndIsAudited()
    {
        await GiveRoleAsync(AppRoles.Cashier);
        var original = await ReadAsync();

        Assert.True((await SetRoleAsync(_userId, AppRoles.Admin)).IsSuccess);

        var (roles, stamp, entries) = await ReadAsync();
        Assert.Equal([AppRoles.Admin], roles);
        Assert.NotEqual(original.Stamp, stamp);
        var entry = Assert.Single(entries);
        Assert.Equal(AuditActions.RoleChanged, entry.Action);
        Assert.Equal(_actor.Id, entry.UserId);
        Assert.Equal("Usuario", entry.EntityType);
        Assert.Equal(_userId.ToString(), entry.EntityId);
        Assert.Equal("""{"role":"Cajero"}""", entry.Before);
        Assert.Equal("""{"role":"Admin"}""", entry.After);
    }

    [Fact]
    public async Task UserWithoutRole_GetsIt()
    {
        Assert.True((await SetRoleAsync(_userId, AppRoles.Cashier)).IsSuccess);

        var (roles, _, entries) = await ReadAsync();
        Assert.Equal([AppRoles.Cashier], roles);
        Assert.Equal("""{"role":null}""", Assert.Single(entries).Before);
    }

    [Fact]
    public async Task UserWithTwoRoles_KeepsOnlyTheChosenOne()
    {
        await GiveRoleAsync(AppRoles.Cashier);
        await GiveRoleAsync(AppRoles.Admin);

        Assert.True((await SetRoleAsync(_userId, AppRoles.Admin)).IsSuccess);

        var (roles, _, entries) = await ReadAsync();
        Assert.Equal([AppRoles.Admin], roles);
        Assert.Equal("""{"role":"Admin,Cajero"}""", Assert.Single(entries).Before);
    }

    [Fact]
    public async Task SameRole_ChangesNothing()
    {
        await GiveRoleAsync(AppRoles.Cashier);
        var original = await ReadAsync();

        Assert.True((await SetRoleAsync(_userId, AppRoles.Cashier)).IsSuccess);

        var (_, stamp, entries) = await ReadAsync();
        Assert.Equal(original.Stamp, stamp);
        Assert.Empty(entries);
    }

    [Fact]
    public async Task UnknownUser_IsNotFound()
    {
        var result = await SetRoleAsync(Guid.NewGuid(), AppRoles.Admin);

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Empty((await ReadAsync()).Entries);
    }

    [Fact]
    public async Task FailedEntry_KeepsThePreviousRole()
    {
        await GiveRoleAsync(AppRoles.Cashier);
        using (var command = _connection.CreateCommand())
        {
            command.CommandText =
                "CREATE TRIGGER Fail BEFORE INSERT ON AuditEntries BEGIN SELECT RAISE(ABORT, 'fallo'); END";
            command.ExecuteNonQuery();
        }

        await Assert.ThrowsAsync<DbUpdateException>(() => SetRoleAsync(_userId, AppRoles.Admin));

        Assert.Equal([AppRoles.Cashier], (await ReadAsync()).Roles);
    }
}
