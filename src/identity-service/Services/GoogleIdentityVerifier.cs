using Google.Apis.Auth;
using identity_service.Models;
using Microsoft.Extensions.Options;

namespace identity_service.Services;

public sealed class GoogleIdentityVerifier
{
    private readonly GoogleAuthOptions _options;

    public GoogleIdentityVerifier(IOptions<GoogleAuthOptions> options)
    {
        _options = options.Value;
    }

    public async Task<SsoLoginRequest> VerifyAsync(GoogleLoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Credential))
        {
            throw new ArgumentException("credential is required");
        }

        if (_options.ClientIds.Count == 0)
        {
            throw new InvalidOperationException("GoogleAuth.ClientIds is not configured.");
        }

        GoogleJsonWebSignature.Payload payload;
        try
        {
            payload = await GoogleJsonWebSignature.ValidateAsync(
                request.Credential.Trim(),
                new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = _options.ClientIds
                });
        }
        catch (InvalidJwtException ex)
        {
            throw new ArgumentException("Google credential is invalid.", ex);
        }

        if (!payload.EmailVerified)
        {
            throw new ArgumentException("Google account email is not verified.");
        }

        var email = payload.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        var hostedDomain = payload.HostedDomain?.Trim().ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Google account email is missing.");
        }

        var allowedDomains = _options.AllowedHostedDomains
            .Where(domain => !string.IsNullOrWhiteSpace(domain))
            .Select(domain => domain.Trim().ToLowerInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var emailDomain = email.Split('@').LastOrDefault() ?? string.Empty;
        if (!allowedDomains.Contains(hostedDomain) && !allowedDomains.Contains(emailDomain))
        {
            throw new ArgumentException("Only Google Workspace accounts under TDMU domains are allowed.");
        }

        return new SsoLoginRequest(
            Email: email,
            DisplayName: payload.Name,
            ExternalId: payload.Subject,
            RoleCode: email.EndsWith("@student.tdmu.edu.vn", StringComparison.OrdinalIgnoreCase) ? "STUDENT" : "STAFF");
    }
}
