namespace identity_service.Models;

public record RegisterRequest(
    string Username,
    string Email,
    string Password,
    string DisplayName,
    string RoleCode,
    string? Phone,
    long? UnitIdFromContent);

public record LoginRequest(string UsernameOrEmail, string Password);

public record SsoLoginRequest(
    string Email,
    string? DisplayName,
    string? ExternalId,
    string? RoleCode);

public record GoogleLoginRequest(string Credential);

public record ForgotPasswordRequest(string UsernameOrEmail);

public record ResetPasswordRequest(string Token, string NewPassword);

public record LogoutRequest(string? Reason);

public record ValidateTokenRequest(string Token);

public record AuthUserDto(
    long Id,
    string? Username,
    string? ExternalId,
    string? Email,
    string? Phone,
    string DisplayName,
    string RoleCode,
    string RoleName,
    long? UnitIdFromContent,
    bool Active,
    DateTime CreatedAt,
    DateTime? LastLoginAt);

public record AuthResponse(
    string Token,
    AuthUserDto User,
    DateTime ExpiresAtUtc,
    string TokenType = "Bearer");

public record SessionValidationResponse(
    bool Valid,
    AuthUserDto? User,
    DateTime? ExpiresAtUtc,
    string? Jti,
    string? Error = null);

public record RoleDto(int Id, string Code, string Name, string? Description);

public record PermissionDto(int Id, string Code, string Name, string ModuleCode, string? Description);

public record RolePermissionsDto(RoleDto Role, IReadOnlyList<PermissionDto> Permissions);

public record UpdateUserRoleRequest(string RoleCode);

public record AdminAssignUserRoleRequest(long? RoleId, string? RoleCode);

public record AdminUpdateUserStatusRequest(string Status);

public record AdminCreateRoleRequest(string Code, string Name, string? Description, bool IsSystemRole = false);

public record AdminAssignPermissionRequest(string? PermissionId, string? PermissionCode);

public record RolePermissionAssignmentDto(int RoleId, int PermissionId, DateTime AssignedAtUtc);

public record AuditLogDto(
    long Id,
    long? UserId,
    string Action,
    string? Detail,
    string? IpAddress,
    string? UserAgent,
    DateTime CreatedAtUtc);
