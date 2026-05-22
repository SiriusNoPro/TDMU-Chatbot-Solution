using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using support_service.Models;

namespace support_service.Services;

public sealed class CloudinaryStorageService
{
    private readonly HttpClient _httpClient;
    private readonly CloudinaryOptions _options;

    public CloudinaryStorageService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _options = configuration.GetSection("Cloudinary").Get<CloudinaryOptions>() ?? new CloudinaryOptions();
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_options.CloudName) &&
        !string.IsNullOrWhiteSpace(_options.ApiKey) &&
        !string.IsNullOrWhiteSpace(_options.ApiSecret);

    public async Task<SupportAttachmentDto> UploadTicketFileAsync(
        SupportTicketDto ticket,
        IFormFile file,
        long? messageId,
        string? uploadedByName,
        string? uploadedByEmail,
        CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException("Cloudinary is not configured.");
        }

        if (file.Length <= 0)
        {
            throw new ArgumentException("Uploaded file is empty.");
        }

        var folderPath = BuildTicketFolderPath(ticket, messageId);
        await EnsureFolderAsync(folderPath, cancellationToken);

        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var signedParameters = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["folder"] = folderPath,
            ["timestamp"] = timestamp,
            ["unique_filename"] = "true",
            ["use_filename"] = "true",
        };

        var signature = SignParameters(signedParameters);
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(folderPath), "folder");
        content.Add(new StringContent(timestamp), "timestamp");
        content.Add(new StringContent(_options.ApiKey), "api_key");
        content.Add(new StringContent("true"), "unique_filename");
        content.Add(new StringContent("true"), "use_filename");
        content.Add(new StringContent(signature), "signature");

        await using var stream = file.OpenReadStream();
        using var streamContent = new StreamContent(stream);
        if (!string.IsNullOrWhiteSpace(file.ContentType))
        {
            streamContent.Headers.ContentType = MediaTypeHeaderValue.Parse(file.ContentType);
        }

        content.Add(streamContent, "file", file.FileName);

        using var response = await _httpClient.PostAsync(
            $"https://api.cloudinary.com/v1_1/{_options.CloudName}/auto/upload",
            content,
            cancellationToken);

        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Cloudinary upload failed: {payload}");
        }

        using var document = JsonDocument.Parse(payload);
        var root = document.RootElement;

        return new SupportAttachmentDto(
            0,
            ticket.Id,
            messageId,
            root.GetProperty("public_id").GetString() ?? string.Empty,
            root.GetProperty("secure_url").GetString() ?? string.Empty,
            root.GetProperty("resource_type").GetString() ?? "raw",
            root.TryGetProperty("format", out var format) ? format.GetString() : null,
            root.TryGetProperty("original_filename", out var originalFilename) && !string.IsNullOrWhiteSpace(originalFilename.GetString())
                ? originalFilename.GetString()!
                : file.FileName,
            string.IsNullOrWhiteSpace(file.ContentType) ? null : file.ContentType,
            root.TryGetProperty("bytes", out var bytes) ? bytes.GetInt64() : file.Length,
            folderPath,
            string.IsNullOrWhiteSpace(uploadedByName) ? null : uploadedByName.Trim(),
            string.IsNullOrWhiteSpace(uploadedByEmail) ? null : uploadedByEmail.Trim(),
            DateTime.UtcNow);
    }

    private async Task EnsureFolderAsync(string folderPath, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://api.cloudinary.com/v1_1/{_options.CloudName}/folders/{Uri.EscapeDataString(folderPath)}");

        var credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_options.ApiKey}:{_options.ApiSecret}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode || response.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            return;
        }

        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        if (payload.Contains("already exists", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        throw new InvalidOperationException($"Cloudinary folder creation failed: {payload}");
    }

    private string BuildTicketFolderPath(SupportTicketDto ticket, long? messageId)
    {
        var baseFolder = _options.RootFolder.Trim().Trim('/');
        var ticketSegment = SanitizeFolderSegment(ticket.Code);
        if (messageId.HasValue)
        {
            return $"{baseFolder}/tickets/{ticketSegment}/messages/{messageId.Value}";
        }

        return $"{baseFolder}/tickets/{ticketSegment}";
    }

    private string SignParameters(SortedDictionary<string, string> parameters)
    {
        var serialized = string.Join("&", parameters.Select(pair => $"{pair.Key}={pair.Value}"));
        var input = $"{serialized}{_options.ApiSecret}";

        if (string.Equals(_options.SignatureAlgorithm, "sha256", StringComparison.OrdinalIgnoreCase))
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        var sha1 = SHA1.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(sha1).ToLowerInvariant();
    }

    private static string SanitizeFolderSegment(string value)
    {
        var buffer = new StringBuilder();
        foreach (var ch in value.Trim())
        {
            if (char.IsLetterOrDigit(ch) || ch is '-' or '_')
            {
                buffer.Append(ch);
            }
            else if (ch is '.' or ' ')
            {
                buffer.Append('-');
            }
        }

        var sanitized = buffer.ToString().Trim('-');
        return string.IsNullOrWhiteSpace(sanitized) ? "ticket" : sanitized.ToLowerInvariant();
    }
}
