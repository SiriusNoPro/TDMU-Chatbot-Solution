namespace identity_service.Services;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "tdmu.identity-service";
    public string Audience { get; set; } = "tdmu.web";
    public string SecretKey { get; set; } = "CHANGE_ME_TO_A_LONG_RANDOM_SECRET_KEY_AT_LEAST_32_CHARS";
    public int ExpirationMinutes { get; set; } = 480;
}
