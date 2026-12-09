using application.Users;
using application.Users.Dtos;

namespace UnitTests.Application;

/// <summary>Generador de tokens para los tests: devuelve un token identificable y guarda el usuario recibido.</summary>
internal sealed class FakeTokenGenerator : ITokenGenerator
{
    public static readonly DateTime ExpiresAt = new(2026, 12, 1, 13, 0, 0, DateTimeKind.Utc);

    public UserResponse? LastUser { get; private set; }

    public IReadOnlyList<string>? LastRoles { get; private set; }

    public LoginResponse Generate(UserResponse user, IReadOnlyList<string> roles)
    {
        LastUser = user;
        LastRoles = roles;
        return new LoginResponse($"token-{user.Id}", ExpiresAt);
    }
}
