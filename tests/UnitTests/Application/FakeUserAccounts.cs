using application.Common;
using application.Users;
using application.Users.Dtos;

namespace UnitTests.Application;

/// <summary>Cuentas en memoria para los tests: registra lo recibido y devuelve el resultado configurado.</summary>
internal sealed class FakeUserAccounts : IUserAccounts
{
    public int Calls { get; private set; }

    public (string Email, string Password, string? FullName)? LastCreate { get; private set; }

    /// <summary>Si tiene valor, <see cref="CreateAsync"/> devuelve este error en lugar de crear el usuario.</summary>
    public Error? CreateError { get; set; }

    public Task<Result<UserResponse>> CreateAsync(
        string email,
        string password,
        string? fullName,
        CancellationToken cancellationToken)
    {
        Calls++;
        LastCreate = (email, password, fullName);

        Result<UserResponse> result = CreateError is null
            ? new UserResponse(Guid.NewGuid(), email, fullName)
            : CreateError;
        return Task.FromResult(result);
    }
}
