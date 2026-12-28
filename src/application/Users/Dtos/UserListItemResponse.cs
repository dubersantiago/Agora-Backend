namespace application.Users.Dtos;

/// <summary>Usuario en la lista del admin (BE-03). <see cref="Role"/> es nulo si no tiene ninguno.</summary>
public sealed record UserListItemResponse(Guid Id, string Email, string? FullName, string? Role, bool IsActive);
