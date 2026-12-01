using application.Users.Dtos;

namespace application.Users;

/// <summary>Emite el access token del usuario autenticado (USR-001 D-01, D-04). La implementa infraestructura.</summary>
public interface ITokenGenerator
{
    LoginResponse Generate(UserResponse user);
}
