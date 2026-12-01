using application.Common;
using application.Users;
using application.Users.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace infrastructure.Identity;

public sealed class UserAccounts(UserManager<ApplicationUser> userManager) : IUserAccounts
{
    private const string EmailField = "Email";
    private const string PasswordField = "Password";

    public async Task<Result<UserResponse>> CreateAsync(
        string email,
        string password,
        string? fullName,
        CancellationToken cancellationToken)
    {
        // UserName = email: el login es por email (D-03) y el índice único de NormalizedUserName impide emails
        // repetidos en la base (el de NormalizedEmail no es único).
        var user = new ApplicationUser { UserName = email, Email = email, FullName = fullName };

        // UserManager (registrado por AddIdentityCore) no recibe el token: se respeta al menos antes de guardar.
        cancellationToken.ThrowIfCancellationRequested();

        IdentityResult result;
        try
        {
            result = await userManager.CreateAsync(user, password);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry })
        {
            // Otra petición registró el mismo email entre la validación de Identity y el guardado.
            return DuplicateEmail();
        }

        return result.Succeeded
            ? new UserResponse(user.Id, user.Email!, user.FullName)
            : ToError(result.Errors);
    }

    private static Error DuplicateEmail() => Error.Conflict("Ya existe un usuario con ese email.");

    /// <summary>
    /// Duplicados → 409; errores de contraseña → campo <c>Password</c>; el resto (email o nombre de usuario
    /// inválido, que aquí son el mismo dato) → campo <c>Email</c>.
    /// </summary>
    private static Error ToError(IEnumerable<IdentityError> errors)
    {
        var list = errors.ToList();
        if (list.Any(error => error.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                or nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            return DuplicateEmail();
        }

        return Error.Validation(list
            .GroupBy(error => error.Code.StartsWith(PasswordField, StringComparison.Ordinal) ? PasswordField : EmailField)
            .ToDictionary(group => group.Key, group => group.Select(error => error.Description).Distinct().ToArray()));
    }
}
