namespace application.Users.Commands;

/// <summary>El admin pone una clave nueva a un usuario (BE-03).</summary>
public sealed record ChangeUserPasswordCommand(Guid UserId, string? Password);
