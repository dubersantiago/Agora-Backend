namespace application.Users.Commands;

/// <summary>Cambiar el rol de un usuario (BE-03).</summary>
public sealed record ChangeUserRoleCommand(Guid UserId, string? Role);
