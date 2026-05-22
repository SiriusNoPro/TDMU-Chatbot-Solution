using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace content_service.Services;

public class CloudinaryUploadService
{
    private readonly HttpClient _httpClient;
    private readonly CloudinaryOptions _options;

    public CloudinaryUploadService(HttpClient httpClient, IOptions<CloudinaryOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<CloudinaryUploadResult> UploadAsync(IFormFile file, string? folder, CancellationToken cancellationToken)
    {
        if (!_options.IsConfigured)
        {
            throw new InvalidOperationException("Cloudinary is not configured.");
        }

        if (file.Length <= 0)
        {
            throw new InvalidOperationException("Uploaded file is empty.");
        }

        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var resolvedFolder = string.IsNullOrWhiteSpace(folder) ? _options.Folder : folder.Trim();
        var signature = Sign(new SortedDictionary<string, string>
        {
            ["folder"] = resolvedFolder,
            ["timestamp"] = timestamp.ToString(CultureInfo.InvariantCulture)
        });

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(_options.ApiKey), "api_key");
        form.Add(new StringContent(timestamp.ToString(CultureInfo.InvariantCulture)), "timestamp");
        form.Add(new StringContent(resolvedFolder), "folder");
        form.Add(new StringContent(signature), "signature");

        await using var fileStream = file.OpenReadStream();
        var fileContent = new StreamContent(fileStream);
        if (!string.IsNullOrWhiteSpace(file.ContentType))
        {
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(file.ContentType);
        }
        form.Add(fileContent, "file", file.FileName);

        using var response = await _httpClient.PostAsync(BuildUploadUrl(), form, cancellationToken);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Cloudinary upload failed: {(int)response.StatusCode} {payload}");
        }

        using var document = JsonDocument.Parse(payload);
        var root = document.RootElement;
        return new CloudinaryUploadResult(
            GetString(root, "public_id") ?? string.Empty,
            GetString(root, "secure_url") ?? GetString(root, "url") ?? string.Empty,
            GetString(root, "url"),
            GetString(root, "resource_type") ?? "raw",
            GetString(root, "asset_id"),
            GetLong(root, "bytes") ?? file.Length,
            GetString(root, "format"),
            resolvedFolder,
            payload);
    }

    public async Task<CloudinaryDestroyResult> DestroyAsync(string publicId, string resourceType, CancellationToken cancellationToken)
    {
        if (!_options.IsConfigured)
        {
            throw new InvalidOperationException("Cloudinary is not configured.");
        }

        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var resolvedResourceType = string.IsNullOrWhiteSpace(resourceType) ? "raw" : resourceType.Trim();
        var signature = Sign(new SortedDictionary<string, string>
        {
            ["invalidate"] = "true",
            ["public_id"] = publicId,
            ["timestamp"] = timestamp.ToString(CultureInfo.InvariantCulture)
        });

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(_options.ApiKey), "api_key");
        form.Add(new StringContent(publicId), "public_id");
        form.Add(new StringContent("true"), "invalidate");
        form.Add(new StringContent(timestamp.ToString(CultureInfo.InvariantCulture)), "timestamp");
        form.Add(new StringContent(signature), "signature");

        using var response = await _httpClient.PostAsync(BuildDestroyUrl(resolvedResourceType), form, cancellationToken);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Cloudinary destroy failed: {(int)response.StatusCode} {payload}");
        }

        using var document = JsonDocument.Parse(payload);
        var root = document.RootElement;
        return new CloudinaryDestroyResult(
            GetString(root, "result") ?? "unknown",
            payload);
    }

    private string BuildUploadUrl() => $"https://api.cloudinary.com/v1_1/{_options.CloudName}/auto/upload";

    private string BuildDestroyUrl(string resourceType) => $"https://api.cloudinary.com/v1_1/{_options.CloudName}/{resourceType}/destroy";

    private string Sign(SortedDictionary<string, string> parameters)
    {
        var raw = string.Join("&", parameters.Where(static kvp => !string.IsNullOrWhiteSpace(kvp.Value)).Select(static kvp => $"{kvp.Key}={kvp.Value}"));
        using var sha1 = SHA1.Create();
        var bytes = sha1.ComputeHash(Encoding.UTF8.GetBytes(raw + _options.ApiSecret));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static string? GetString(JsonElement element, string name)
        => element.TryGetProperty(name, out var property) && property.ValueKind != JsonValueKind.Null ? property.GetString() : null;

    private static long? GetLong(JsonElement element, string name)
        => element.TryGetProperty(name, out var property) && property.TryGetInt64(out var value) ? value : null;
}

public record CloudinaryUploadResult(
    string PublicId,
    string SecureUrl,
    string? Url,
    string ResourceType,
    string? AssetId,
    long Bytes,
    string? Format,
    string Folder,
    string RawResponseJson);

public record CloudinaryDestroyResult(string Result, string RawResponseJson);
