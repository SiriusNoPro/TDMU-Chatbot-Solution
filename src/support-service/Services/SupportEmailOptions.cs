namespace support_service.Services;

public sealed class SupportEmailOptions
{
    public bool Enabled { get; init; }
    public string? Host { get; init; }
    public int Port { get; init; } = 587;
    public bool EnableSsl { get; init; } = true;
    public string? Username { get; init; }
    public string? Password { get; init; }
    public string? FromEmail { get; init; }
    public string? FromDisplayName { get; init; }
    public string? ReplyToEmail { get; init; }
    public string SubjectPrefix { get; init; } = "[TDMU Support]";

    public bool IsConfigured =>
        Enabled &&
        !string.IsNullOrWhiteSpace(Host) &&
        Port > 0 &&
        !string.IsNullOrWhiteSpace(FromEmail);

    public static SupportEmailOptions FromConfig(IConfiguration configuration)
    {
        var section = configuration.GetSection("SupportEmail");
        return new SupportEmailOptions
        {
            Enabled = bool.TryParse(section["Enabled"], out var enabled) && enabled,
            Host = section["Host"],
            Port = int.TryParse(section["Port"], out var port) ? port : 587,
            EnableSsl = bool.TryParse(section["EnableSsl"], out var enableSsl) ? enableSsl : true,
            Username = section["Username"],
            Password = section["Password"],
            FromEmail = section["FromEmail"],
            FromDisplayName = section["FromDisplayName"],
            ReplyToEmail = section["ReplyToEmail"],
            SubjectPrefix = string.IsNullOrWhiteSpace(section["SubjectPrefix"])
                ? "[TDMU Support]"
                : section["SubjectPrefix"]!.Trim()
        };
    }
}
