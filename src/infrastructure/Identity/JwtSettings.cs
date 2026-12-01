using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace infrastructure.Identity;

/// <summary>
/// Configuración del JWT (USR-001 D-04), leída de las variables <c>JWT_*</c> del .env. La usan la generación del
/// token y, en la API, su validación.
/// </summary>
public sealed record JwtSettings(string Secret, string Issuer, string Audience, int ExpirationMinutes)
{
    /// <summary>HS256 necesita una clave de al menos 256 bits.</summary>
    public const int MinSecretLength = 32;

    public const int DefaultExpirationMinutes = 60;

    /// <summary>Clave HS256: la misma para firmar (<see cref="JwtTokenGenerator"/>) y para validar (API).</summary>
    public SymmetricSecurityKey CreateSigningKey() => new(Encoding.UTF8.GetBytes(Secret));

    /// <summary>Lee y valida la configuración; falla al iniciar la app con un mensaje que apunta a .env.example.</summary>
    public static JwtSettings FromConfiguration(IConfiguration configuration)
    {
        var secret = Required(configuration, "JWT_SECRET");
        if (secret.Length < MinSecretLength)
        {
            throw new InvalidOperationException(
                $"JWT_SECRET debe tener al menos {MinSecretLength} caracteres. Revisa tu archivo .env (ver .env.example).");
        }

        var expirationMinutes = DefaultExpirationMinutes;
        var rawExpiration = configuration["JWT_EXPIRATION_MINUTES"];
        if (!string.IsNullOrWhiteSpace(rawExpiration)
            && (!int.TryParse(rawExpiration, out expirationMinutes) || expirationMinutes <= 0))
        {
            throw new InvalidOperationException(
                "JWT_EXPIRATION_MINUTES debe ser un número entero mayor que 0. Revisa tu archivo .env (ver .env.example).");
        }

        return new JwtSettings(
            secret,
            Required(configuration, "JWT_ISSUER"),
            Required(configuration, "JWT_AUDIENCE"),
            expirationMinutes);
    }

    private static string Required(IConfiguration configuration, string key) =>
        configuration[key] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException(
                $"Falta la variable de configuración '{key}'. Revisa tu archivo .env (ver .env.example).");
}
