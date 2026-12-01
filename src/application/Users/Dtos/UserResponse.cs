namespace application.Users.Dtos;

public sealed record UserResponse(Guid Id, string Email, string? FullName);
