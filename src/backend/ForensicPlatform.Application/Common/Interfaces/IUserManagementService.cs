using ForensicPlatform.Application.DTOs.Users;

namespace ForensicPlatform.Application.Common.Interfaces;

public interface IUserManagementService
{
    Task<IReadOnlyList<UserListItemDto>> ListUsersAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<UserListItemDto?> GetUserAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken = default);
    Task<(UserListItemDto? User, string? Error)> CreateUserAsync(
        Guid tenantId,
        CreateUserRequestDto request,
        Guid actorUserId,
        CancellationToken cancellationToken = default);
    Task<(UserListItemDto? User, string? Error)> UpdateUserAsync(
        Guid tenantId,
        Guid userId,
        UpdateUserRequestDto request,
        Guid actorUserId,
        CancellationToken cancellationToken = default);
    Task<(UserListItemDto? User, string? Error)> AssignRolesAsync(
        Guid tenantId,
        Guid userId,
        AssignUserRolesRequestDto request,
        IReadOnlyList<string> actorRoles,
        Guid actorUserId,
        CancellationToken cancellationToken = default);
    Task<(bool Success, string? Error)> DeactivateUserAsync(
        Guid tenantId,
        Guid userId,
        Guid actorUserId,
        CancellationToken cancellationToken = default);
    Task<ProfileDto?> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<(ProfileDto? Profile, string? Error)> UpdateProfileAsync(
        Guid userId,
        UpdateProfileRequestDto request,
        CancellationToken cancellationToken = default);
    Task<(bool Success, string? Error)> ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequestDto request,
        CancellationToken cancellationToken = default);
    IReadOnlyList<RoleOptionDto> ListRoleOptions();
}
