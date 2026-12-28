namespace application.Users.Commands;

/// <summary>
/// Alta de usuario por el admin (BE-01): email, contraseña, nombre opcional y rol opcional
/// (<see cref="UserRoles.Cashier"/> si se omite).
/// </summary>
public sealed record RegisterUserCommand(string Email, string Password, string? FullName, string? Role = null);
