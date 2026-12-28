namespace application.Users;

/// <summary>Nombres de los roles de usuario (BE-01). Viajan tal cual en el JWT y en <c>/api/auth/me</c>.</summary>
public static class UserRoles
{
    public const string Admin = "Admin";

    public const string Cashier = "Cajero";
}
