using application.Common;
using application.Users;
using application.Users.Dtos;
using infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace infrastructure.Identity;

public sealed class UserAccounts(UserManager<ApplicationUser> userManager, AgoraDbContext dbContext) : IUserAccounts
{
    private const string EmailField = "Email";
    private const string PasswordField = "Password";

    // Hash con el mismo algoritmo y costo que el hasher por defecto, para igualar el tiempo del login fallido.
    private static readonly string DummyPasswordHash =
        new PasswordHasher<ApplicationUser>().HashPassword(new ApplicationUser(), Guid.NewGuid().ToString());

    public async Task<Result<UserResponse>> CreateAsync(
        string email,
        string password,
        string? fullName,
        string role,
        CancellationToken cancellationToken)
    {
        // UserName = email: el login es por email (D-03) y el índice único de NormalizedUserName impide emails
        // repetidos en la base (el de NormalizedEmail no es único).
        var user = new ApplicationUser { UserName = email, Email = email, FullName = fullName };

        // UserManager (registrado por AddIdentityCore) no recibe el token: se respeta al menos antes de guardar.
        cancellationToken.ThrowIfCancellationRequested();

        // Usuario y rol en una sola transacción: si falla el rol, no queda un usuario sin él.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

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

        if (!result.Succeeded)
        {
            return ToError(result.Errors);
        }

        var roleResult = await userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"No se pudo asignar el rol {role}: {string.Join(" ", roleResult.Errors.Select(error => error.Description))}");
        }

        await transaction.CommitAsync(cancellationToken);

        return new UserResponse(user.Id, user.Email!, user.FullName);
    }

    public async Task<UserResponse?> FindByCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            // Se calcula un hash igual: sin esto, responder más rápido delataría que el email no está registrado.
            userManager.PasswordHasher.VerifyHashedPassword(new ApplicationUser(), DummyPasswordHash, password);
            return null;
        }

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            return null;
        }

        return new UserResponse(user.Id, user.Email!, user.FullName);
    }

    public async Task<IReadOnlyList<string>> GetRolesAsync(Guid userId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByIdAsync(userId.ToString());
        return user is null ? [] : (await userManager.GetRolesAsync(user)).ToList();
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
