using System.Security.Claims;
using application.Users;
using application.Users.Dtos;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace infrastructure.Identity;

/// <summary>Access token JWT firmado con HS256 (USR-001 D-04).</summary>
public sealed class JwtTokenGenerator(JwtSettings settings, TimeProvider timeProvider) : ITokenGenerator
{
    private readonly SigningCredentials _credentials = new(settings.CreateSigningKey(), SecurityAlgorithms.HmacSha256);

    private readonly JsonWebTokenHandler _handler = new();

    /// <summary>Nombre del claim con los roles; <c>Program.cs</c> lo usa como <c>RoleClaimType</c> al validar.</summary>
    public const string RoleClaim = "role";

    public LoginResponse Generate(UserResponse user, IReadOnlyList<string> roles, string securityStamp)
    {
        // Truncado a segundos, como los claims iat/nbf/exp: expiresAt coincide exactamente con el exp del token.
        var now = DateTimeOffset.FromUnixTimeSeconds(timeProvider.GetUtcNow().ToUnixTimeSeconds()).UtcDateTime;
        var expiresAt = now.AddMinutes(settings.ExpirationMinutes);

        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            SigningCredentials = _credentials,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(SessionValidator.StampClaim, SessionValidator.StampClaimValue(securityStamp)),
                .. roles.Select(role => new Claim(RoleClaim, role)),
            ]),
        });

        return new LoginResponse(token, expiresAt);
    }
}
