using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using identity_service.Models;
using identity_service.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace identity_service.Controllers;

[ApiController]
[Route("auth")]
public class AuthController : ControllerBase
{
    private readonly IdentityRepository _repository;
    private readonly JwtTokenService _jwtTokenService;
    private readonly GoogleIdentityVerifier _googleIdentityVerifier;

    public AuthController(IdentityRepository repository, JwtTokenService jwtTokenService, GoogleIdentityVerifier googleIdentityVerifier)
    {
        _repository = repository;
        _jwtTokenService = jwtTokenService;
        _googleIdentityVerifier = googleIdentityVerifier;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _repository.RegisterAsync(request, cancellationToken);
            await _repository.WriteAuditLogAsync(response.User.Id, "REGISTER", $"User registered with role {response.User.RoleCode}.", GetIpAddress(), GetUserAgent(), cancellationToken);
            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            await _repository.WriteAuditLogAsync(null, "REGISTER_FAILED", ex.Message, GetIpAddress(), GetUserAgent(), cancellationToken);
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await _repository.LoginAsync(request, cancellationToken);
        if (result == null)
        {
            await _repository.WriteAuditLogAsync(null, "LOGIN_FAILED", $"Login failed for {request.UsernameOrEmail}.", GetIpAddress(), GetUserAgent(), cancellationToken);
            return Unauthorized(new { error = "invalid credentials" });
        }

        await _repository.WriteAuditLogAsync(result.User.Id, "LOGIN", "User logged in successfully.", GetIpAddress(), GetUserAgent(), cancellationToken);
        return Ok(result);
    }

    [HttpPost("sso")]
    public async Task<IActionResult> SsoLogin([FromBody] SsoLoginRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _repository.LoginWithSsoAsync(request, cancellationToken);
            await _repository.WriteAuditLogAsync(response.User.Id, "SSO_LOGIN", "User logged in with SSO.", GetIpAddress(), GetUserAgent(), cancellationToken);
            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            await _repository.WriteAuditLogAsync(null, "SSO_LOGIN_FAILED", ex.Message, GetIpAddress(), GetUserAgent(), cancellationToken);
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("google")]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var ssoRequest = await _googleIdentityVerifier.VerifyAsync(request, cancellationToken);
            var response = await _repository.LoginWithSsoAsync(ssoRequest, cancellationToken);
            await _repository.WriteAuditLogAsync(response.User.Id, "GOOGLE_LOGIN", "User logged in with Google Workspace.", GetIpAddress(), GetUserAgent(), cancellationToken);
            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            await _repository.WriteAuditLogAsync(null, "GOOGLE_LOGIN_FAILED", ex.Message, GetIpAddress(), GetUserAgent(), cancellationToken);
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            await _repository.WriteAuditLogAsync(null, "GOOGLE_LOGIN_FAILED", ex.Message, GetIpAddress(), GetUserAgent(), cancellationToken);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = ex.Message });
        }
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var token = await _repository.CreatePasswordResetTokenAsync(request, cancellationToken);
        if (token == null)
        {
            await _repository.WriteAuditLogAsync(null, "FORGOT_PASSWORD_FAILED", $"Forgot password user not found for {request.UsernameOrEmail}.", GetIpAddress(), GetUserAgent(), cancellationToken);
            return NotFound();
        }

        await _repository.WriteAuditLogAsync(null, "FORGOT_PASSWORD", $"Password reset token generated for {request.UsernameOrEmail}.", GetIpAddress(), GetUserAgent(), cancellationToken);
        return Ok(new { resetToken = token });
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var updated = await _repository.ResetPasswordAsync(request, cancellationToken);
        if (!updated)
        {
            await _repository.WriteAuditLogAsync(null, "RESET_PASSWORD_FAILED", "Invalid or expired reset token.", GetIpAddress(), GetUserAgent(), cancellationToken);
            return BadRequest(new { error = "invalid or expired token" });
        }

        await _repository.WriteAuditLogAsync(null, "RESET_PASSWORD", "Password reset successfully.", GetIpAddress(), GetUserAgent(), cancellationToken);
        return Ok(new { status = "password reset" });
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest? request, CancellationToken cancellationToken)
    {
        var bearerToken = GetBearerToken();
        var userId = GetCurrentUserId();
        JwtSecurityToken? jwtToken = null;
        var principal = string.IsNullOrWhiteSpace(bearerToken) ? null : _jwtTokenService.ValidateToken(bearerToken, out jwtToken);
        var jti = principal?.FindFirstValue(JwtRegisteredClaimNames.Jti) ?? jwtToken?.Id;

        if (string.IsNullOrWhiteSpace(bearerToken) || string.IsNullOrWhiteSpace(jti) || userId == null || jwtToken == null)
        {
            return BadRequest(new { error = "unable to resolve current session" });
        }

        var expiresAtUtc = jwtToken.ValidTo;
        await _repository.RevokeTokenAsync(jti, userId.Value, expiresAtUtc, request?.Reason, GetIpAddress(), GetUserAgent(), cancellationToken);
        await _repository.WriteAuditLogAsync(userId.Value, "LOGOUT", request?.Reason ?? "User logged out.", GetIpAddress(), GetUserAgent(), cancellationToken);
        return Ok(new { status = "logged out" });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var user = await _repository.GetUserByIdAsync(userId.Value, cancellationToken);
        return user == null ? Unauthorized() : Ok(user);
    }

    [Authorize]
    [HttpGet("validate")]
    public async Task<IActionResult> ValidateCurrentSession(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized(new SessionValidationResponse(false, null, null, null, "invalid token claims"));
        }

        var user = await _repository.GetUserByIdAsync(userId.Value, cancellationToken);
        if (user == null)
        {
            return Unauthorized(new SessionValidationResponse(false, null, null, null, "user not found"));
        }

        var bearerToken = GetBearerToken();
        JwtSecurityToken? jwtToken = null;
        var principal = string.IsNullOrWhiteSpace(bearerToken) ? null : _jwtTokenService.ValidateToken(bearerToken, out jwtToken);
        var expiresAtUtc = jwtToken?.ValidTo;
        var jti = principal?.FindFirstValue(JwtRegisteredClaimNames.Jti) ?? jwtToken?.Id ?? User.FindFirstValue(JwtRegisteredClaimNames.Jti);

        return Ok(new SessionValidationResponse(
            true,
            user,
            expiresAtUtc,
            jti,
            null));
    }

    [HttpPost("validate")]
    public async Task<IActionResult> ValidateToken([FromBody] ValidateTokenRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
        {
            return BadRequest(new SessionValidationResponse(false, null, null, null, "token is required"));
        }

        var principal = _jwtTokenService.ValidateToken(request.Token, out var jwtToken);
        if (principal == null || jwtToken == null)
        {
            return Unauthorized(new SessionValidationResponse(false, null, null, null, "invalid token"));
        }

        var jti = principal.FindFirstValue(JwtRegisteredClaimNames.Jti);
        if (!string.IsNullOrWhiteSpace(jti) && await _repository.IsTokenRevokedAsync(jti, cancellationToken))
        {
            return Unauthorized(new SessionValidationResponse(false, null, null, jti, "token revoked"));
        }

        var userIdRaw = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!long.TryParse(userIdRaw, out var userId))
        {
            return Unauthorized(new SessionValidationResponse(false, null, null, jti, "invalid user claim"));
        }

        var user = await _repository.GetUserByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            return Unauthorized(new SessionValidationResponse(false, null, null, jti, "user not found"));
        }

        return Ok(new SessionValidationResponse(
            true,
            user,
            jwtToken.ValidTo,
            jti,
            null));
    }

    private long? GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return long.TryParse(raw, out var userId) ? userId : null;
    }

    private string? GetBearerToken()
    {
        var header = Request.Headers.Authorization.ToString();
        if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return header[7..].Trim();
        }

        return null;
    }

    private string? GetIpAddress() => HttpContext.Connection.RemoteIpAddress?.ToString();

    private string? GetUserAgent() => Request.Headers.UserAgent.ToString();
}
