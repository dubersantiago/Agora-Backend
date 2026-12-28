using application.Common;
using application.Users;
using application.Users.Dtos;

namespace UnitTests.Application;

/// <summary>Cuentas en memoria para los tests: registra lo recibido y devuelve el resultado configurado.</summary>
internal sealed class FakeUserAccounts : IUserAccounts
{
    public int Calls { get; private set; }

    public (string Email, string Password, string? FullName)? LastCreate { get; private set; }

    public string? LastCreateRole { get; private set; }

    public Actor? LastCreateActor { get; private set; }

    /// <summary>Si tiene valor, <see cref="CreateAsync"/> devuelve este error en lugar de crear el usuario.</summary>
    public Error? CreateError { get; set; }

    public Task<Result<UserResponse>> CreateAsync(
        string email,
        string password,
        string? fullName,
        string role,
        Actor actor,
        CancellationToken cancellationToken)
    {
        Calls++;
        LastCreate = (email, password, fullName);
        LastCreateRole = role;
        LastCreateActor = actor;

        Result<UserResponse> result = CreateError is null
            ? new UserResponse(Guid.NewGuid(), email, fullName)
            : CreateError;
        return Task.FromResult(result);
    }

    public (Guid UserId, bool IsActive, Actor Actor)? LastSetActive { get; private set; }

    public Task<Result> SetActiveAsync(Guid userId, bool isActive, Actor actor, CancellationToken cancellationToken)
    {
        Calls++;
        LastSetActive = (userId, isActive, actor);
        return Task.FromResult(Result.Success());
    }

    public (Guid UserId, string Role, Actor Actor)? LastSetRole { get; private set; }

    public Task<Result> SetRoleAsync(Guid userId, string role, Actor actor, CancellationToken cancellationToken)
    {
        Calls++;
        LastSetRole = (userId, role, actor);
        return Task.FromResult(Result.Success());
    }

    public (Guid UserId, string Password, Actor Actor)? LastSetPassword { get; private set; }

    public Task<Result> SetPasswordAsync(Guid userId, string password, Actor actor, CancellationToken cancellationToken)
    {
        Calls++;
        LastSetPassword = (userId, password, actor);
        return Task.FromResult(Result.Success());
    }

    public Task<IReadOnlyList<UserListItemResponse>> ListAsync(CancellationToken cancellationToken)
    {
        Calls++;
        return Task.FromResult<IReadOnlyList<UserListItemResponse>>([]);
    }

    /// <summary>Usuario que <see cref="FindByCredentialsAsync"/> reconoce con <see cref="ValidPassword"/>.</summary>
    public UserResponse? ExistingUser { get; set; }

    public string ValidPassword { get; set; } = "Clave#1";

    public string? LastFindEmail { get; private set; }

    /// <summary>Roles que devuelve <see cref="GetRolesAsync"/> para cualquier usuario.</summary>
    public IReadOnlyList<string> Roles { get; set; } = [];

    public Guid? LastRolesUserId { get; private set; }

    public Task<string> GetSecurityStampAsync(Guid userId, CancellationToken cancellationToken)
    {
        Calls++;
        return Task.FromResult($"sello-{userId}");
    }

    public Task<IReadOnlyList<string>> GetRolesAsync(Guid userId, CancellationToken cancellationToken)
    {
        Calls++;
        LastRolesUserId = userId;
        return Task.FromResult(Roles);
    }

    public Task<UserResponse?> FindByCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        Calls++;
        LastFindEmail = email;

        var user = ExistingUser is not null && ExistingUser.Email == email && password == ValidPassword
            ? ExistingUser
            : null;
        return Task.FromResult(user);
    }
}
