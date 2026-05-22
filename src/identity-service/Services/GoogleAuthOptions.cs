namespace identity_service.Services;

public sealed class GoogleAuthOptions
{
    public const string SectionName = "GoogleAuth";

    public List<string> ClientIds { get; init; } = new();

    public List<string> AllowedHostedDomains { get; init; } = new()
    {
        "tdmu.edu.vn",
        "student.tdmu.edu.vn"
    };
}
