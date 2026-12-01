namespace application.Users.Dtos;

/// <summary>Access token JWT y su vencimiento en UTC (USR-001 D-04).</summary>
public sealed record LoginResponse(string AccessToken, DateTime ExpiresAt);
