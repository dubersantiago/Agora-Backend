namespace application.Users.Commands;

/// <summary>Registro público de usuario: email, contraseña y nombre opcional, sin roles (USR-001 D-02).</summary>
public sealed record RegisterUserCommand(string Email, string Password, string? FullName);
