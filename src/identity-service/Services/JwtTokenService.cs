using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using identity_service.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace identity_service.Services;

public sealed class JwtTokenService
{
    private readonly JwtOptions _options;
    private readonly SigningCredentials _signingCredentials;

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey));
        _signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
    }

    public JwtTokenResult CreateToken(AuthUserDto user)
    {
        var now = DateTime.UtcNow;
        var expiresAtUtc = now.AddMinutes(_options.ExpirationMinutes);
        var jti = Guid.NewGuid().ToString("N");

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username ?? user.Email ?? user.DisplayName),
            new(JwtRegisteredClaimNames.UniqueName, user.Username ?? user.Email ?? user.DisplayName),
            new(JwtRegisteredClaimNames.Jti, jti),
            new(ClaimTypes.Role, user.RoleCode),
            new("display_name", user.DisplayName)
        };

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            claims.Add(new Claim(JwtRegisteredClaimNames.Email, user.Email));
            claims.Add(new Claim(ClaimTypes.Email, user.Email));
        }

        if (!string.IsNullOrWhiteSpace(user.ExternalId))
        {
            claims.Add(new Claim("external_id", user.ExternalId));
        }

        var jwt = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAtUtc,
            signingCredentials: _signingCredentials);

        var token = new JwtSecurityTokenHandler().WriteToken(jwt);
        return new JwtTokenResult(token, jti, expiresAtUtc);
    }

    public ClaimsPrincipal? ValidateToken(string token, out JwtSecurityToken? jwtToken, bool validateLifetime = true)
    {
        jwtToken = null;
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var handler = new JwtSecurityTokenHandler();
        try
        {
            var principal = handler.ValidateToken(token, BuildValidationParameters(_options, validateLifetime), out var validatedToken);
            jwtToken = validatedToken as JwtSecurityToken;
            return principal;
        }
        catch
        {
            return null;
        }
    }

    public static TokenValidationParameters BuildValidationParameters(JwtOptions options, bool validateLifetime = true)
    {
        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = options.Issuer,
            ValidateAudience = true,
            ValidAudience = options.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SecretKey)),
            ValidateLifetime = validateLifetime,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
    }
}

public sealed record JwtTokenResult(string Token, string Jti, DateTime ExpiresAtUtc);
