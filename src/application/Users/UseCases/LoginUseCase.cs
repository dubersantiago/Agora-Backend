using application.Common;
using application.Users.Commands;
using application.Users.Dtos;
using FluentValidation;

namespace application.Users.UseCases;

public sealed class LoginUseCase(
    IUserAccounts accounts,
    ITokenGenerator tokenGenerator,
    IValidator<LoginCommand> validator)
{
    public async Task<Result<LoginResponse>> ExecuteAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        var user = await accounts.FindByCredentialsAsync(command.Email.Trim(), command.Password, cancellationToken);
        if (user is null)
        {
            // Mismo mensaje si el email no existe o la contraseña es incorrecta: no revela qué emails están registrados.
            return Error.Unauthorized("Email o contraseña incorrectos.");
        }

        var roles = await accounts.GetRolesAsync(user.Id, cancellationToken);
        var securityStamp = await accounts.GetSecurityStampAsync(user.Id, cancellationToken);
        return tokenGenerator.Generate(user, roles, securityStamp);
    }
}
