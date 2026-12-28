using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace infrastructure.Identity;

/// <summary>
/// Crea los roles de <see cref="AppRoles"/> y el usuario admin de <c>ADMIN_EMAIL</c>/<c>ADMIN_PASSWORD</c>.
/// Idempotente: solo crea lo que falta y no cambia la contraseña de un usuario que ya existe.
/// </summary>
public sealed class AdminSeeder(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    IConfiguration configuration,
    ILogger<AdminSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        // Antes de mirar ADMIN_*: el rol Cajero hace falta para crear usuarios aunque no se siembre el admin.
        await EnsureRoleAsync(AppRoles.Cashier);

        var email = configuration["ADMIN_EMAIL"]?.Trim();
        var password = configuration["ADMIN_PASSWORD"];

        if (string.IsNullOrEmpty(email) && string.IsNullOrEmpty(password))
        {
            logger.LogWarning("ADMIN_EMAIL y ADMIN_PASSWORD no están configuradas: no se crea el usuario admin.");
            return;
        }

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            throw new InvalidOperationException(
                "Para crear el usuario admin hacen falta ADMIN_EMAIL y ADMIN_PASSWORD (o ninguna de las dos). "
                + "Revisa tu archivo .env (ver .env.example).");
        }

        cancellationToken.ThrowIfCancellationRequested();

        await EnsureRoleAsync(AppRoles.Admin);

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            // UserName = email, igual que el registro (UserAccounts.CreateAsync).
            user = new ApplicationUser { UserName = email, Email = email };
            EnsureSucceeded(await userManager.CreateAsync(user, password), "crear el usuario admin");
            logger.LogInformation("Usuario admin {Email} creado.", email);
        }

        if (!await userManager.IsInRoleAsync(user, AppRoles.Admin))
        {
            if (!await userManager.CheckPasswordAsync(user, password))
            {
                // El email ya tenía cuenta (creada por un admin, o cuando el registro era público). Su contraseña no se cambia.
                logger.LogWarning(
                    "{Email} ya existía con otra contraseña: recibe el rol Admin pero se entra con su contraseña "
                    + "actual, no con ADMIN_PASSWORD. Si no reconoces esa cuenta, cambia ADMIN_EMAIL.",
                    email);
            }

            EnsureSucceeded(await userManager.AddToRoleAsync(user, AppRoles.Admin), "asignar el rol Admin");
            logger.LogInformation("Rol {Role} asignado a {Email}.", AppRoles.Admin, email);
        }
    }

    private async Task EnsureRoleAsync(string role)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            EnsureSucceeded(await roleManager.CreateAsync(new IdentityRole<Guid>(role)), $"crear el rol {role}");
            logger.LogInformation("Rol {Role} creado.", role);
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string action)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join(" ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException(
                $"No se pudo {action}: {errors} Revisa ADMIN_EMAIL y ADMIN_PASSWORD en tu archivo .env (ver .env.example).");
        }
    }
}
