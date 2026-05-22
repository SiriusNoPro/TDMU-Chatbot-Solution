namespace support_service.Services;

public sealed class CloudinaryOptions
{
    public string CloudName { get; init; } = string.Empty;
    public string ApiKey { get; init; } = string.Empty;
    public string ApiSecret { get; init; } = string.Empty;
    public string RootFolder { get; init; } = "tdmu-ai-chatbot/support";
    public string SignatureAlgorithm { get; init; } = "sha1";
}
