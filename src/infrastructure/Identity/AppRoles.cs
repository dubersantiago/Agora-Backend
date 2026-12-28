using application.Users;

namespace infrastructure.Identity;

/// <summary>Roles de Identity que usa la API.</summary>
public static class AppRoles
{
    /// <summary>Administra el catálogo: crear, editar y borrar categorías.</summary>
    public const string Admin = UserRoles.Admin;

    /// <summary>Atiende la caja. Es el rol por defecto de los usuarios que crea el admin.</summary>
    public const string Cashier = UserRoles.Cashier;
}
