using System.Security.Claims;
using application.Users.Dtos;
using infrastructure.Identity;
using infrastructure.Persistence;
using infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;

namespace IntegrationTests.Users;

/// <summary>Login de usuarios inactivos y vigencia de los tokens (BE-03), con Identity sobre SQLite en memoria.</summary>
public sealed class SessionTests : IAsyncLifetime
{
    private const string Email = "ana@agora.test";
    private const string Password = "Clave#1";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly ServiceProvider _services;
    private readonly JwtTokenGenerator _tokens = new(
        new JwtSettings(new string('k', JwtSettings.MinSecretLength), "agora", "agora", 60),
        TimeProvider.System);

    private Guid _userId;

    public SessionTests()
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
        await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().CreateAsync(user, Password);
        _userId = user.Id;
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private async Task<T> WithContextAsync<T>(Func<IServiceProvider, AgoraDbContext, Task<T>> action)
    {
        using var scope = _services.CreateScope();
        return await action(scope.ServiceProvider, scope.ServiceProvider.GetRequiredService<AgoraDbContext>());
    }

    private Task<UserResponse?> LoginAsync() => WithContextAsync((services, context) =>
        new UserAccounts(
                services.GetRequiredService<UserManager<ApplicationUser>>(), context, new AuditRepository(context))
            .FindByCredentialsAsync(Email, Password, default));

    private Task<bool> IsValidAsync(ClaimsPrincipal principal) => WithContextAsync((_, context) =>
        new SessionValidator(context).IsValidAsync(principal, default));

    private Task<int> ChangeUserAsync(Action<ApplicationUser> change) => WithContextAsync(async (_, context) =>
    {
        change(await context.Users.SingleAsync());
        return await context.SaveChangesAsync();
    });

    /// <summary>Claims de un token emitido por la API para el usuario tal como está ahora.</summary>
    private async Task<ClaimsPrincipal> TokenAsync()
    {
        var stamp = await WithContextAsync(async (_, context) => (await context.Users.SingleAsync()).SecurityStamp!);
        var token = _tokens.Generate(new UserResponse(_userId, Email, null), [], stamp).AccessToken;
        return new ClaimsPrincipal(new ClaimsIdentity(new JsonWebToken(token).Claims));
    }

    [Fact]
    public async Task ActiveUser_LogsInAndKeepsTheSession()
    {
        Assert.NotNull(await LoginAsync());
        Assert.True(await IsValidAsync(await TokenAsync()));
    }

    [Fact]
    public async Task InactiveUser_CannotLogInNorUseItsToken()
    {
        var token = await TokenAsync();

        await ChangeUserAsync(user => user.IsActive = false);

        Assert.Null(await LoginAsync());
        Assert.False(await IsValidAsync(token));
    }

    [Fact]
    public async Task RenewedStamp_InvalidatesOlderTokens()
    {
        var token = await TokenAsync();

        await ChangeUserAsync(user => user.SecurityStamp = Guid.NewGuid().ToString());

        Assert.False(await IsValidAsync(token));
        Assert.True(await IsValidAsync(await TokenAsync()));
    }

    [Fact]
    public async Task TokenWithoutStamp_IsNotValid()
    {
        var principal = new ClaimsPrincipal(
            new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, _userId.ToString())]));

        Assert.False(await IsValidAsync(principal));
    }
}
