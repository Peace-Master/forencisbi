using ForensicPlatform.Application.Common;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Application.DTOs.Users;
using ForensicPlatform.Domain.Interfaces;
using ForensicPlatform.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ForensicPlatform.API.Controllers;

[ApiController]
[Route("api/v1/users")]
[Authorize]
public class UsersController(IUserManagementService users, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UserListItemDto>>>> List(CancellationToken cancellationToken)
    {
        if (!EnsureAdmin(out var failure)) return failure;
        if (currentUser.TenantId is null) return Unauthorized();

        var result = await users.ListUsersAsync(currentUser.TenantId.Value, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<UserListItemDto>>.Ok(result));
    }

    [HttpGet("roles")]
    public ActionResult<ApiResponse<IReadOnlyList<RoleOptionDto>>> ListRoles()
    {
        if (!EnsureAdmin(out var failure)) return failure;
        return Ok(ApiResponse<IReadOnlyList<RoleOptionDto>>.Ok(users.ListRoleOptions()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<UserListItemDto>>> Get(Guid id, CancellationToken cancellationToken)
    {
        if (!EnsureAdmin(out var failure)) return failure;
        if (currentUser.TenantId is null) return Unauthorized();

        var user = await users.GetUserAsync(currentUser.TenantId.Value, id, cancellationToken);
        return user is null
            ? NotFound(ApiResponse<UserListItemDto>.Fail("User not found."))
            : Ok(ApiResponse<UserListItemDto>.Ok(user));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<UserListItemDto>>> Create(
        [FromBody] CreateUserRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!EnsureAdmin(out var failure)) return failure;
        if (currentUser.TenantId is null || currentUser.UserId is null) return Unauthorized();

        var (user, error) = await users.CreateUserAsync(
            currentUser.TenantId.Value,
            request,
            currentUser.UserId.Value,
            cancellationToken);

        return error is not null
            ? BadRequest(ApiResponse<UserListItemDto>.Fail(error))
            : Ok(ApiResponse<UserListItemDto>.Ok(user!, "User created."));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<UserListItemDto>>> Update(
        Guid id,
        [FromBody] UpdateUserRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!EnsureAdmin(out var failure)) return failure;
        if (currentUser.TenantId is null || currentUser.UserId is null) return Unauthorized();

        var (user, error) = await users.UpdateUserAsync(
            currentUser.TenantId.Value,
            id,
            request,
            currentUser.UserId.Value,
            cancellationToken);

        if (error is not null)
            return error == "User not found."
                ? NotFound(ApiResponse<UserListItemDto>.Fail(error))
                : BadRequest(ApiResponse<UserListItemDto>.Fail(error));

        return Ok(ApiResponse<UserListItemDto>.Ok(user!, "User updated."));
    }

    [HttpPut("{id:guid}/roles")]
    public async Task<ActionResult<ApiResponse<UserListItemDto>>> AssignRoles(
        Guid id,
        [FromBody] AssignUserRolesRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!EnsureAdmin(out var failure)) return failure;
        if (currentUser.TenantId is null || currentUser.UserId is null) return Unauthorized();

        var (user, error) = await users.AssignRolesAsync(
            currentUser.TenantId.Value,
            id,
            request,
            currentUser.Roles,
            currentUser.UserId.Value,
            cancellationToken);

        if (error is not null)
            return error == "User not found."
                ? NotFound(ApiResponse<UserListItemDto>.Fail(error))
                : BadRequest(ApiResponse<UserListItemDto>.Fail(error));

        return Ok(ApiResponse<UserListItemDto>.Ok(user!, "Roles updated."));
    }

    [HttpPost("{id:guid}/deactivate")]
    public async Task<ActionResult<ApiResponse<object>>> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        if (!EnsureAdmin(out var failure)) return failure;
        if (currentUser.TenantId is null || currentUser.UserId is null) return Unauthorized();

        var (success, error) = await users.DeactivateUserAsync(
            currentUser.TenantId.Value,
            id,
            currentUser.UserId.Value,
            cancellationToken);

        if (!success)
            return error == "User not found."
                ? NotFound(ApiResponse<object>.Fail(error!))
                : BadRequest(ApiResponse<object>.Fail(error!));

        return Ok(ApiResponse<object>.Ok(new { id }, "User deactivated."));
    }

    private bool EnsureAdmin(out ActionResult failure)
    {
        if (UserAccess.CanManageUsers(currentUser))
        {
            failure = null!;
            return true;
        }

        failure = Forbid();
        return false;
    }
}

[ApiController]
[Route("api/v1/profile")]
[Authorize]
public class ProfileController(IUserManagementService users, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<ProfileDto>>> Get(CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null) return Unauthorized();
        var profile = await users.GetProfileAsync(currentUser.UserId.Value, cancellationToken);
        return profile is null
            ? NotFound(ApiResponse<ProfileDto>.Fail("Profile not found."))
            : Ok(ApiResponse<ProfileDto>.Ok(profile));
    }

    [HttpPut]
    public async Task<ActionResult<ApiResponse<ProfileDto>>> Update(
        [FromBody] UpdateProfileRequestDto request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null) return Unauthorized();

        var (profile, error) = await users.UpdateProfileAsync(currentUser.UserId.Value, request, cancellationToken);
        return error is not null
            ? BadRequest(ApiResponse<ProfileDto>.Fail(error))
            : Ok(ApiResponse<ProfileDto>.Ok(profile!, "Profile updated."));
    }

    [HttpPost("change-password")]
    public async Task<ActionResult<ApiResponse<object>>> ChangePassword(
        [FromBody] ChangePasswordRequestDto request,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null) return Unauthorized();

        var (success, error) = await users.ChangePasswordAsync(currentUser.UserId.Value, request, cancellationToken);
        return success
            ? Ok(ApiResponse<object>.Ok(new { changed = true }, "Password changed."))
            : BadRequest(ApiResponse<object>.Fail(error!));
    }
}
