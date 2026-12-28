using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;

namespace infrastructure.Identity;

/// <summary>
/// Comprueba contra la base que la sesión de un token siga vigente (BE-03 D-01): el usuario está activo y su sello
/// de seguridad no cambió desde que se emitió. Quien cambie rol, clave o estado debe renovar el sello.
/// </summary>
public sealed class SessionValidator(AgoraDbContext context)
{
    public const string StampClaim = "stamp";

    /// <summary>El token lleva el hash del sello, no el sello: el contenido del JWT es legible.</summary>
    public static string StampClaimValue(string securityStamp) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(securityStamp)));

    public async Task<bool> IsValidAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId)
            || principal.FindFirstValue(StampClaim) is not { Length: > 0 } stamp)
        {
            return false;
        }

        var user = await context.Users
            .AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new { user.IsActive, user.SecurityStamp })
            .FirstOrDefaultAsync(cancellationToken);

        return user is { IsActive: true, SecurityStamp: not null } && StampClaimValue(user.SecurityStamp) == stamp;
    }
}
