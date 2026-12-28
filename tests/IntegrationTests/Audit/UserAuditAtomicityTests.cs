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

namespace IntegrationTests.Audit;

/// <summary>R-AUD-01 al crear usuarios, con Identity real sobre SQLite en memoria (BE-02 D-03).</summary>
public sealed class UserAuditAtomicityTests : IAsyncLifetime
{
    private const string Role = "Cajero";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly Actor _actor = new(Guid.NewGuid(), "admin@agora.test");
    private readonly ServiceProvider _services;

    public UserAuditAtomicityTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AgoraDbContext>(options => options.UseSqlite(_connection));
        services.AddIdentityCore<ApplicationUser>(options => options.User.RequireUniqueEmail = true)
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AgoraDbContext>();
        _services = services.BuildServiceProvider();
    }

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        using var scope = _services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AgoraDbContext>().Database.EnsureCreatedAsync();
        await scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>()
            .CreateAsync(new IdentityRole<Guid>(Role));
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private async Task<Result<UserResponse>> CreateUserAsync(string password = "Clave#1")
    {
        using var scope = _services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AgoraDbContext>();
        var accounts = new UserAccounts(
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
            context,
            new AuditRepository(context));

        return await accounts.CreateAsync("ana@agora.test", password, "Ana Peña", Role, _actor, default);
    }

    private async Task<(int Users, List<AuditEntry> Entries)> ReadAsync()
    {
        using var scope = _services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AgoraDbContext>();
        return (await context.Users.CountAsync(), await context.AuditEntries.ToListAsync());
    }

    [Fact]
    public async Task CreatedUser_IsAuditedWithoutThePassword()
    {
        var result = await CreateUserAsync();

        var (users, entries) = await ReadAsync();
        Assert.Equal(1, users);
        var entry = Assert.Single(entries);
        Assert.Equal(AuditActions.UserCreated, entry.Action);
        Assert.Equal(_actor.Id, entry.UserId);
        Assert.Equal(_actor.Email, entry.UserName);
        Assert.Equal("Usuario", entry.EntityType);
        Assert.Equal(result.Value.Id.ToString(), entry.EntityId);
        Assert.Equal("""{"email":"ana@agora.test","fullName":"Ana Peña","role":"Cajero"}""", entry.After);
        Assert.Null(entry.Before);
    }

    [Fact]
    public async Task InvalidPassword_LeavesNoEntry()
    {
        var result = await CreateUserAsync("x");

        Assert.False(result.IsSuccess);
        var (users, entries) = await ReadAsync();
        Assert.Equal(0, users);
        Assert.Empty(entries);
    }

    [Fact]
    public async Task DuplicateEmail_DoesNotAddAnotherEntry()
    {
        await CreateUserAsync();

        var result = await CreateUserAsync();

        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        var (users, entries) = await ReadAsync();
        Assert.Equal(1, users);
        Assert.Single(entries);
    }

    [Fact]
    public async Task FailedEntry_DoesNotCreateTheUser()
    {
        using (var command = _connection.CreateCommand())
        {
            command.CommandText =
                "CREATE TRIGGER Fail BEFORE INSERT ON AuditEntries BEGIN SELECT RAISE(ABORT, 'fallo'); END";
            command.ExecuteNonQuery();
        }

        await Assert.ThrowsAsync<DbUpdateException>(() => CreateUserAsync());

        var (users, entries) = await ReadAsync();
        Assert.Equal(0, users);
        Assert.Empty(entries);
    }
}
