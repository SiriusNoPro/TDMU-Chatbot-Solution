using identity_service.Models;
using identity_service.Services;
using Microsoft.AspNetCore.Mvc;

namespace identity_service.Controllers;

[ApiController]
[Route("access-control")]
public class AccessControlController : ControllerBase
{
    private readonly IdentityRepository _repository;

    public AccessControlController(IdentityRepository repository)
    {
        _repository = repository;
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers(CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetUsersAsync(cancellationToken));
    }

    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles(CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetRolesAsync(cancellationToken));
    }

    [HttpGet("permissions")]
    public async Task<IActionResult> GetPermissions(CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetPermissionsAsync(cancellationToken));
    }

    [HttpGet("role-permissions")]
    public async Task<IActionResult> GetRolePermissions(CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetRolePermissionsAsync(cancellationToken));
    }

    [HttpPatch("users/{userId:long}/role")]
    public async Task<IActionResult> UpdateUserRole(long userId, [FromBody] UpdateUserRoleRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var user = await _repository.UpdateUserRoleAsync(userId, request, cancellationToken);
            return user == null ? NotFound() : Ok(user);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("admin/users")]
    public async Task<IActionResult> AdminGetUsers([FromQuery] string? role = null, [FromQuery] string? status = null, CancellationToken cancellationToken = default)
    {
        bool? active = status?.Trim().ToLowerInvariant() switch
        {
            "active" => true,
            "locked" => false,
            "inactive" => false,
            _ => null
        };

        return Ok(await _repository.GetUsersAsync(cancellationToken, role, active));
    }

    [HttpGet("admin/users/{userId:long}")]
    public async Task<IActionResult> AdminGetUser(long userId, CancellationToken cancellationToken)
    {
        var user = await _repository.GetUserByIdAsync(userId, cancellationToken);
        return user == null ? NotFound() : Ok(user);
    }

    [HttpPost("admin/users/{userId:long}/roles")]
    public async Task<IActionResult> AdminAssignUserRole(long userId, [FromBody] AdminAssignUserRoleRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var user = await _repository.AdminAssignUserRoleAsync(userId, request, cancellationToken);
            if (user == null)
            {
                return NotFound();
            }

            await _repository.WriteAuditLogAsync(userId, "ADMIN_ASSIGN_ROLE", $"Assigned role {user.RoleCode}.", GetIpAddress(), GetUserAgent(), cancellationToken);
            return Ok(user);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPatch("admin/users/{userId:long}/status")]
    public async Task<IActionResult> AdminUpdateUserStatus(long userId, [FromBody] AdminUpdateUserStatusRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var user = await _repository.UpdateUserStatusAsync(userId, request, cancellationToken);
            if (user == null)
            {
                return NotFound();
            }

            await _repository.WriteAuditLogAsync(userId, "ADMIN_UPDATE_USER_STATUS", $"Updated status to {request.Status}.", GetIpAddress(), GetUserAgent(), cancellationToken);
            return Ok(user);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("admin/roles")]
    public async Task<IActionResult> AdminGetRoles(CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetRolesAsync(cancellationToken));
    }

    [HttpPost("admin/roles")]
    public async Task<IActionResult> AdminCreateRole([FromBody] AdminCreateRoleRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _repository.CreateRoleAsync(request, cancellationToken);
            await _repository.WriteAuditLogAsync(null, "ADMIN_CREATE_ROLE", $"Created role {created.Code}.", GetIpAddress(), GetUserAgent(), cancellationToken);
            return StatusCode(StatusCodes.Status201Created, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("admin/permissions")]
    public async Task<IActionResult> AdminGetPermissions(CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetPermissionsAsync(cancellationToken));
    }

    [HttpPost("admin/roles/{roleId:int}/permissions")]
    public async Task<IActionResult> AdminAssignPermissionToRole(int roleId, [FromBody] AdminAssignPermissionRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _repository.AssignPermissionToRoleAsync(roleId, request, cancellationToken);
            await _repository.WriteAuditLogAsync(null, "ADMIN_ASSIGN_PERMISSION", $"Assigned permission {result.PermissionId} to role {result.RoleId}.", GetIpAddress(), GetUserAgent(), cancellationToken);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("admin/roles/{roleId:int}/permissions/{permissionRef}")]
    public async Task<IActionResult> AdminRemovePermissionFromRole(int roleId, string permissionRef, CancellationToken cancellationToken)
    {
        var removed = await _repository.RemovePermissionFromRoleAsync(roleId, permissionRef, cancellationToken);
        if (!removed)
        {
            return NotFound();
        }

        await _repository.WriteAuditLogAsync(null, "ADMIN_REMOVE_PERMISSION", $"Removed permission {permissionRef} from role {roleId}.", GetIpAddress(), GetUserAgent(), cancellationToken);
        return NoContent();
    }

    [HttpGet("admin/role-permissions")]
    public async Task<IActionResult> AdminGetRolePermissions(CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetRolePermissionsAsync(cancellationToken));
    }

    [HttpGet("admin/audit-logs")]
    public async Task<IActionResult> AdminGetAuditLogs([FromQuery] long? userId = null, [FromQuery] int? days = 7, CancellationToken cancellationToken = default)
    {
        var safeDays = days is null or <= 0 ? 7 : days.Value;
        return Ok(await _repository.GetAuditLogsAsync(userId, safeDays, cancellationToken));
    }

    private string? GetIpAddress() => HttpContext.Connection.RemoteIpAddress?.ToString();

    private string? GetUserAgent() => Request.Headers.UserAgent.ToString();
}
