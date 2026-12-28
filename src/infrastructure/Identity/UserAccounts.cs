using application.Common;
using application.Users;
using application.Users.Dtos;
using domain.Audit;
using infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace infrastructure.Identity;

public sealed class UserAccounts(
    UserManager<ApplicationUser> userManager,
    AgoraDbContext dbContext,
    IAuditRepository audit) : IUserAccounts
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
        Actor actor,
        CancellationToken cancellationToken)
    {
        // UserName = email: el login es por email (D-03) y el índice único de NormalizedUserName impide emails
        // repetidos en la base (el de NormalizedEmail no es único).
        var user = new ApplicationUser { UserName = email, Email = email, FullName = fullName };

        // UserManager (registrado por AddIdentityCore) no recibe el token: se respeta al menos antes de guardar.
        cancellationToken.ThrowIfCancellationRequested();

        // Usuario, rol y bitácora en una sola transacción (R-AUD-01): si falla algo, no queda nada.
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

        audit.Add(AuditEntry.Create(
            actor.Id,
            actor.Email,
            AuditActions.UserCreated,
            "Usuario",
            user.Id.ToString(),
            after: AuditJson.Serialize(new { email, fullName, role })));
        await dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new UserResponse(user.Id, user.Email!, user.FullName);
    }

    public async Task<Result> SetActiveAsync(
        Guid userId,
        bool isActive,
        Actor actor,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Error.NotFound($"No existe el usuario {userId}.");
        }

        if (user.IsActive == isActive)
        {
            return Result.Success();
        }

        // Cambio y bitácora en una sola transacción (R-AUD-01).
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Renovar el sello guarda el usuario completo y deja sin efecto sus tokens (BE-03 D-01).
        user.IsActive = isActive;
        var result = await userManager.UpdateSecurityStampAsync(user);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"No se pudo cambiar el estado: {string.Join(" ", result.Errors.Select(error => error.Description))}");
        }

        audit.Add(AuditEntry.Create(
            actor.Id,
            actor.Email,
            isActive ? AuditActions.UserActivated : AuditActions.UserDeactivated,
            "Usuario",
            user.Id.ToString(),
            before: AuditJson.Serialize(new { isActive = !isActive }),
            after: AuditJson.Serialize(new { isActive })));
        await dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> SetRoleAsync(
        Guid userId,
        string role,
        Actor actor,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Error.NotFound($"No existe el usuario {userId}.");
        }

        var roles = (await userManager.GetRolesAsync(user)).Order(StringComparer.Ordinal).ToList();
        if (roles is [var current] && current == role)
        {
            return Result.Success();
        }

        // Roles, sello y bitácora en una sola transacción (R-AUD-01).
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        EnsureSucceeded(await userManager.RemoveFromRolesAsync(user, roles));
        EnsureSucceeded(await userManager.AddToRoleAsync(user, role));

        // Deja sin efecto los tokens con el rol anterior (BE-03 D-01).
        EnsureSucceeded(await userManager.UpdateSecurityStampAsync(user));

        audit.Add(AuditEntry.Create(
            actor.Id,
            actor.Email,
            AuditActions.RoleChanged,
            "Usuario",
            user.Id.ToString(),
            before: AuditJson.Serialize(new { role = roles.Count == 0 ? null : string.Join(",", roles) }),
            after: AuditJson.Serialize(new { role })));
        await dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Result.Success();

        static void EnsureSucceeded(IdentityResult result)
        {
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"No se pudo cambiar el rol: {string.Join(" ", result.Errors.Select(error => error.Description))}");
            }
        }
    }

    public async Task<Result> SetPasswordAsync(
        Guid userId,
        string password,
        Actor actor,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Error.NotFound($"No existe el usuario {userId}.");
        }

        // Quitar, poner y bitácora en una sola transacción: una clave rechazada deja la anterior.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var removed = await userManager.RemovePasswordAsync(user);
        if (!removed.Succeeded)
        {
            throw new InvalidOperationException(
                $"No se pudo cambiar la clave: {string.Join(" ", removed.Errors.Select(error => error.Description))}");
        }

        // Comprueba la política y renueva el sello: los tokens anteriores dejan de servir (BE-03 D-01).
        var added = await userManager.AddPasswordAsync(user, password);
        if (!added.Succeeded)
        {
            return ToError(added.Errors);
        }

        audit.Add(AuditEntry.Create(
            actor.Id,
            actor.Email,
            AuditActions.PasswordChanged,
            "Usuario",
            user.Id.ToString()));
        await dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<IReadOnlyList<UserListItemResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var users = await dbContext.Users
            .AsNoTracking()
            .OrderBy(user => user.Email)
            .Select(user => new { user.Id, user.Email, user.FullName, user.IsActive })
            .ToListAsync(cancellationToken);

        var userRoles = await (
                from userRole in dbContext.UserRoles
                join role in dbContext.Roles on userRole.RoleId equals role.Id
                select new { userRole.UserId, role.Name })
            .ToListAsync(cancellationToken);
        var rolesByUser = userRoles.ToLookup(userRole => userRole.UserId, userRole => userRole.Name);

        return users
            .Select(user => new UserListItemResponse(
                user.Id,
                user.Email!,
                user.FullName,
                rolesByUser[user.Id].Contains(AppRoles.Admin) ? AppRoles.Admin : rolesByUser[user.Id].FirstOrDefault(),
                user.IsActive))
            .ToList();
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

        // La clave se comprueba antes de mirar IsActive: un inactivo tarda lo mismo que una clave equivocada.
        if (!await userManager.CheckPasswordAsync(user, password) || !user.IsActive)
        {
            return null;
        }

        return new UserResponse(user.Id, user.Email!, user.FullName);
    }

    public async Task<string> GetSecurityStampAsync(Guid userId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException($"No existe el usuario {userId}.");
        return await userManager.GetSecurityStampAsync(user);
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
