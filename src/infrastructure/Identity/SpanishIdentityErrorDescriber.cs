using Microsoft.AspNetCore.Identity;

namespace infrastructure.Identity;

/// <summary>
/// Mensajes en español para los errores de Identity que puede ver el cliente al registrarse: política de
/// contraseña por defecto (D-03) y email inválido. Los duplicados se traducen a 409 en <see cref="UserAccounts"/>.
/// </summary>
public sealed class SpanishIdentityErrorDescriber : IdentityErrorDescriber
{
    private const string InvalidEmailMessage = "El email no es válido.";

    public override IdentityError InvalidEmail(string? email) =>
        new() { Code = nameof(InvalidEmail), Description = InvalidEmailMessage };

    // UserName = email y sin restricción de caracteres (D-06): solo aplica a un email vacío, que application ya rechaza.
    public override IdentityError InvalidUserName(string? userName) =>
        new() { Code = nameof(InvalidUserName), Description = InvalidEmailMessage };

    public override IdentityError PasswordTooShort(int length) =>
        new() { Code = nameof(PasswordTooShort), Description = $"La contraseña debe tener al menos {length} caracteres." };

    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        new()
        {
            Code = nameof(PasswordRequiresNonAlphanumeric),
            Description = "La contraseña debe tener al menos un carácter que no sea letra ni número.",
        };

    public override IdentityError PasswordRequiresDigit() =>
        new() { Code = nameof(PasswordRequiresDigit), Description = "La contraseña debe tener al menos un número." };

    public override IdentityError PasswordRequiresLower() =>
        new() { Code = nameof(PasswordRequiresLower), Description = "La contraseña debe tener al menos una minúscula." };

    public override IdentityError PasswordRequiresUpper() =>
        new() { Code = nameof(PasswordRequiresUpper), Description = "La contraseña debe tener al menos una mayúscula." };

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
        new()
        {
            Code = nameof(PasswordRequiresUniqueChars),
            Description = $"La contraseña debe tener al menos {uniqueChars} caracteres distintos.",
        };
}
