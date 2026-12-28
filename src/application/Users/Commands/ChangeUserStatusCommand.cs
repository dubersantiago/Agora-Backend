namespace application.Users.Commands;

/// <summary>Activar o desactivar un usuario (BE-03).</summary>
public sealed record ChangeUserStatusCommand(Guid UserId, bool? IsActive);
