namespace ForensicPlatform.Application.DTOs.Auth;

public record AuthResponseDto(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt,
    UserDto User);

public record UserDto(
    Guid Id,
    Guid TenantId,
    string Email,
    string UserName,
    string FirstName,
    string LastName,
    IReadOnlyList<string> Roles);

public record LoginRequestDto(string Email, string Password, Guid? TenantId);
public record RefreshTokenRequestDto(string RefreshToken);
