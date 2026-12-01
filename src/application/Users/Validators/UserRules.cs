using FluentValidation;

namespace application.Users.Validators;

/// <summary>
/// Límites y reglas de los datos de usuario. Las longitudes se miden después de recortar, igual que lo que se
/// guarda. La política de contraseña no está aquí: la aplica Identity (USR-001 D-03).
/// </summary>
public static class UserRules
{
    /// <summary>Largo de la columna <c>Email</c>/<c>UserName</c> de Identity.</summary>
    public const int EmailMaxLength = 256;

    public const int FullNameMaxLength = 150;

    internal static IRuleBuilderOptions<T, string> UserEmail<T>(this IRuleBuilderInitial<T, string> rule) =>
        rule
            // Un email vacío solo debe reportar "obligatorio", no también "no es válido".
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("El email es obligatorio.")
            .EmailAddress()
            .WithMessage("El email no es válido.")
            // El email puede llegar null (falta en el JSON): NotEmpty ya lo reporta, aquí solo se evita el fallo.
            .Must(email => email is null || email.Trim().Length <= EmailMaxLength)
            .WithMessage($"El email no puede superar {EmailMaxLength} caracteres.");

    internal static IRuleBuilderOptions<T, string?> UserFullName<T>(this IRuleBuilder<T, string?> rule) =>
        rule
            .Must(fullName => fullName is null || fullName.Trim().Length <= FullNameMaxLength)
            .WithMessage($"El nombre completo no puede superar {FullNameMaxLength} caracteres.");
}
