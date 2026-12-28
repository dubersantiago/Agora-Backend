using application.Users.Dtos;

namespace application.Users;

/// <summary>Emite el access token del usuario autenticado (USR-001 D-01, D-04). La implementa infraestructura.</summary>
public interface ITokenGenerator
{
    /// <summary>Genera el token; <paramref name="roles"/> viajan en el claim <c>role</c> (uno por rol).</summary>
    /// <remarks><paramref name="securityStamp"/> permite invalidar el token antes de que venza.</remarks>
    LoginResponse Generate(UserResponse user, IReadOnlyList<string> roles, string securityStamp);
}
