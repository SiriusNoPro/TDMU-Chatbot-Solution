namespace map_service.Services;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "tdmu.identity-service";
    public string Audience { get; set; } = "tdmu.web";
    public string SecretKey { get; set; } = "TDMU_IDENTITY_SERVICE_SUPER_SECRET_KEY_CHANGE_THIS_2026";
}
