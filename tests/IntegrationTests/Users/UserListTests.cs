using application.Users.Dtos;
using infrastructure.Identity;
using infrastructure.Persistence;
using infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrationTests.Users;

/// <summary>Lista de usuarios (BE-03), con Identity sobre SQLite en memoria.</summary>
public sealed class UserListTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly ServiceProvider _services;

    public UserListTests()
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
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private async Task<Guid> AddUserAsync(string email, string? fullName, bool isActive, params string[] roles)
    {
        using var scope = _services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { UserName = email, Email = email, FullName = fullName, IsActive = isActive };
        await users.CreateAsync(user, "Clave#1");
        await users.AddToRolesAsync(user, roles);
        return user.Id;
    }

    private async Task<IReadOnlyList<UserListItemResponse>> ListAsync()
    {
        using var scope = _services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AgoraDbContext>();
        return await new UserAccounts(
                scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
                context,
                new AuditRepository(context))
            .ListAsync(default);
    }

    [Fact]
    public async Task ReturnsEveryUserOrderedByEmail()
    {
        var carla = await AddUserAsync("carla@agora.test", null, isActive: false);
        var beto = await AddUserAsync("beto@agora.test", "Beto Ruiz", isActive: true, AppRoles.Cashier);
        var ana = await AddUserAsync("ana@agora.test", "Ana Peña", isActive: true, AppRoles.Cashier, AppRoles.Admin);

        var users = await ListAsync();

        Assert.Equal(
            [
                new UserListItemResponse(ana, "ana@agora.test", "Ana Peña", AppRoles.Admin, true),
                new UserListItemResponse(beto, "beto@agora.test", "Beto Ruiz", AppRoles.Cashier, true),
                new UserListItemResponse(carla, "carla@agora.test", null, null, false),
            ],
            users);
    }
}
