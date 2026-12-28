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

/// <summary>Activar y desactivar usuarios (BE-03), con Identity sobre SQLite en memoria.</summary>
public sealed class UserStatusTests : IAsyncLifetime
{
    private const string Email = "ana@agora.test";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly Actor _actor = new(Guid.NewGuid(), "admin@agora.test");
    private readonly ServiceProvider _services;

    private Guid _userId;

    public UserStatusTests()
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
        await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().CreateAsync(user, "Clave#1");
        _userId = user.Id;
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private async Task<Result> SetActiveAsync(Guid userId, bool isActive)
    {
        using var scope = _services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AgoraDbContext>();
        var accounts = new UserAccounts(
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
            context,
            new AuditRepository(context));

        return await accounts.SetActiveAsync(userId, isActive, _actor, default);
    }

    private async Task<(ApplicationUser User, List<AuditEntry> Entries)> ReadAsync()
    {
        using var scope = _services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AgoraDbContext>();
        var entries = await context.AuditEntries.ToListAsync();
        return (await context.Users.SingleAsync(), entries.OrderBy(entry => entry.OccurredAt).ToList());
    }

    [Fact]
    public async Task DeactivateAndReactivate_ChangeTheStampAndAreAudited()
    {
        var (original, _) = await ReadAsync();

        Assert.True((await SetActiveAsync(_userId, false)).IsSuccess);
        var (inactive, _) = await ReadAsync();
        Assert.False(inactive.IsActive);
        Assert.NotEqual(original.SecurityStamp, inactive.SecurityStamp);

        Assert.True((await SetActiveAsync(_userId, true)).IsSuccess);
        var (active, entries) = await ReadAsync();
        Assert.True(active.IsActive);
        Assert.NotEqual(inactive.SecurityStamp, active.SecurityStamp);

        Assert.Equal(
            [AuditActions.UserDeactivated, AuditActions.UserActivated],
            entries.Select(entry => entry.Action));
        Assert.Equal(_actor.Id, entries[0].UserId);
        Assert.Equal("Usuario", entries[0].EntityType);
        Assert.Equal(_userId.ToString(), entries[0].EntityId);
        Assert.Equal("""{"isActive":true}""", entries[0].Before);
        Assert.Equal("""{"isActive":false}""", entries[0].After);
    }

    [Fact]
    public async Task SameStatus_ChangesNothing()
    {
        var (original, _) = await ReadAsync();

        Assert.True((await SetActiveAsync(_userId, true)).IsSuccess);

        var (user, entries) = await ReadAsync();
        Assert.Equal(original.SecurityStamp, user.SecurityStamp);
        Assert.Empty(entries);
    }

    [Fact]
    public async Task UnknownUser_IsNotFound()
    {
        var result = await SetActiveAsync(Guid.NewGuid(), false);

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Empty((await ReadAsync()).Entries);
    }

    [Fact]
    public async Task FailedEntry_DoesNotChangeTheUser()
    {
        using (var command = _connection.CreateCommand())
        {
            command.CommandText =
                "CREATE TRIGGER Fail BEFORE INSERT ON AuditEntries BEGIN SELECT RAISE(ABORT, 'fallo'); END";
            command.ExecuteNonQuery();
        }

        await Assert.ThrowsAsync<DbUpdateException>(() => SetActiveAsync(_userId, false));

        Assert.True((await ReadAsync()).User.IsActive);
    }
}
