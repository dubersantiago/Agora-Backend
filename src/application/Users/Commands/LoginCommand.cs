namespace application.Users.Commands;

/// <summary>Inicio de sesión por email y contraseña (USR-001 D-03).</summary>
public sealed record LoginCommand(string Email, string Password);
