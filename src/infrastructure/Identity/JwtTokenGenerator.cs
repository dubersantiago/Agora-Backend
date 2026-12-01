using System.Security.Claims;
using System.Text;
using application.Users;
using application.Users.Dtos;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace infrastructure.Identity;

/// <summary>Access token JWT firmado con HS256 (USR-001 D-04).</summary>
public sealed class JwtTokenGenerator(JwtSettings settings, TimeProvider timeProvider) : ITokenGenerator
{
    private readonly SigningCredentials _credentials = new(
        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Secret)),
        SecurityAlgorithms.HmacSha256);

    private readonly JsonWebTokenHandler _handler = new();

    public LoginResponse Generate(UserResponse user)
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
            ]),
        });

        return new LoginResponse(token, expiresAt);
    }
}
