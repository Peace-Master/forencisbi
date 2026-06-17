namespace ForensicPlatform.Application.DTOs.Users;

public record UserListItemDto(
    Guid Id,
    Guid TenantId,
    string Email,
    string UserName,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    bool IsActive,
    IReadOnlyList<string> Roles,
    DateTime? LastLoginAt,
    DateTime CreatedAt);

public record CreateUserRequestDto(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    IReadOnlyList<string> Roles);

public record UpdateUserRequestDto(
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    bool IsActive);

public record AssignUserRolesRequestDto(IReadOnlyList<string> Roles);

public record UpdateProfileRequestDto(
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber);

public record ChangePasswordRequestDto(
    string CurrentPassword,
    string NewPassword);

public record RoleOptionDto(
    string Name,
    string Description,
    string DisplayName);

public record ProfileDto(
    Guid Id,
    Guid TenantId,
    string Email,
    string UserName,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    bool IsActive,
    IReadOnlyList<string> Roles,
    DateTime? LastLoginAt);
