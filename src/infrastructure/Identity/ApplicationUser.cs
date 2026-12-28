using application.Users.Validators;
using Microsoft.AspNetCore.Identity;

namespace infrastructure.Identity;

/// <summary>
/// Usuario de ASP.NET Core Identity (USR-001 D-01). Vive en infraestructura para que el dominio no dependa
/// de Identity; el login es por email (D-03), así que <c>UserName</c> guarda el mismo email.
/// </summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{
    // Mismo límite que valida application; cambiarlo exige una migración.
    public const int FullNameMaxLength = UserRules.FullNameMaxLength;

    /// <summary>Nombre completo opcional del registro (D-02).</summary>
    public string? FullName { get; set; }

    /// <summary>Un usuario inactivo no puede entrar ni usar los tokens que ya tenía (BE-03).</summary>
    public bool IsActive { get; set; } = true;
}
