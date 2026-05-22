using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;

namespace api_gateway.Controllers;

[ApiController]
[Route("api/facilities")]
public class FacilitiesController : ControllerBase
{
    private static readonly Regex RoomCodePattern = new(@"\b([A-Z]{1,3}\d?)[\.\-](\d{3})\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private readonly HttpClient _http;
    private readonly IConfiguration _config;

    public FacilitiesController(HttpClient http, IConfiguration config)
    {
        _http = http;
        _config = config;
    }

    [HttpGet]
    public async Task<IActionResult> GetFacilities([FromQuery] string? query, CancellationToken cancellationToken)
    {
        try
        {
            var rooms = await LoadRoomsAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(query))
            {
                var normalized = NormalizeText(query);
                rooms = rooms
                    .Where(room =>
                        NormalizeText(room.Code).Contains(normalized, StringComparison.Ordinal) ||
                        NormalizeText(room.Name).Contains(normalized, StringComparison.Ordinal) ||
                        NormalizeText(room.Function).Contains(normalized, StringComparison.Ordinal) ||
                        room.Tags.Any(tag => NormalizeText(tag).Contains(normalized, StringComparison.Ordinal)))
                    .ToList();
            }

            return Ok(rooms);
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = ex.Message });
        }
    }

    [HttpGet("room/{code}")]
    public async Task<IActionResult> GetRoom(string code, CancellationToken cancellationToken)
    {
        try
        {
            var normalizedCode = NormalizeRoomKey(code);
            var room = (await LoadRoomsAsync(cancellationToken))
                .FirstOrDefault(item =>
                    NormalizeRoomKey(item.Code) == normalizedCode ||
                    NormalizeText(item.Name) == NormalizeText(code));

            return room == null ? NotFound() : Ok(room);
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = ex.Message });
        }
    }

    private async Task<List<FacilityRoomDto>> LoadRoomsAsync(CancellationToken cancellationToken)
    {
        var mapBase = _config["Downstream:Map"]?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(mapBase))
        {
            throw new InvalidOperationException("Downstream:Map is not configured.");
        }

        using var response = await _http.GetAsync($"{mapBase}/campus", cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        if (!document.RootElement.TryGetProperty("features", out var features) || features.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var rooms = new Dictionary<string, FacilityRoomDto>(StringComparer.OrdinalIgnoreCase);

        foreach (var feature in features.EnumerateArray())
        {
            if (!feature.TryGetProperty("properties", out var properties) || properties.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var displayName = GetString(properties, "name", "name ", "code");
            if (string.IsNullOrWhiteSpace(displayName) || !LooksLikeRoom(displayName))
            {
                continue;
            }

            var code = NormalizeRoomCode(GetString(properties, "code") ?? displayName);
            var node = GetString(properties, "node") ?? code;
            var function = GetString(properties, "chuc_nang", "function") ?? "Chua cap nhat";
            var openHours = GetString(properties, "gio_hoat_dong", "openHours");
            var restricted = GetBool(properties, "restricted") ||
                string.Equals(GetString(properties, "access", "zone"), "restricted", StringComparison.OrdinalIgnoreCase);

            var building = ExtractBuilding(code, displayName);
            var floor = ExtractFloor(code, displayName);
            var roles = ExtractRoles(properties, restricted);
            var tags = BuildTags(building, floor, function, openHours, roles);

            rooms[code] = new FacilityRoomDto(
                code,
                displayName,
                function,
                openHours,
                node,
                building,
                floor,
                restricted ? "Han che" : string.IsNullOrWhiteSpace(openHours) ? "Chua cap nhat" : "San sang",
                restricted,
                roles,
                tags);
        }

        return rooms.Values
            .OrderBy(room => room.Code, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static bool LooksLikeRoom(string value)
    {
        return RoomCodePattern.IsMatch(value)
            || value.Contains("thu vien", StringComparison.OrdinalIgnoreCase)
            || value.Contains("hoi truong", StringComparison.OrdinalIgnoreCase)
            || value.Contains("phong", StringComparison.OrdinalIgnoreCase);
    }

    private static string? GetString(JsonElement properties, params string[] names)
    {
        foreach (var name in names)
        {
            if (!properties.TryGetProperty(name, out var value))
            {
                continue;
            }

            if (value.ValueKind == JsonValueKind.String)
            {
                var text = value.GetString()?.Trim();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    return text;
                }
            }
            else if (value.ValueKind is JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False)
            {
                return value.ToString();
            }
        }

        return null;
    }

    private static bool GetBool(JsonElement properties, params string[] names)
    {
        foreach (var name in names)
        {
            if (!properties.TryGetProperty(name, out var value))
            {
                continue;
            }

            if (value.ValueKind == JsonValueKind.True)
            {
                return true;
            }

            if (value.ValueKind == JsonValueKind.String && bool.TryParse(value.GetString(), out var parsed))
            {
                return parsed;
            }
        }

        return false;
    }

    private static List<string> ExtractRoles(JsonElement properties, bool restricted)
    {
        var value = GetString(properties, "roles", "allowed_roles", "access");
        var roles = string.IsNullOrWhiteSpace(value)
            ? []
            : value
                .Split([',', ';', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

        if (restricted && roles.Count == 0)
        {
            roles.Add("Restricted");
        }

        return roles;
    }

    private static List<string> BuildTags(string? building, string? floor, string function, string? openHours, IReadOnlyList<string> roles)
    {
        var tags = new List<string>();

        if (!string.IsNullOrWhiteSpace(building))
        {
            tags.Add(building);
            tags.Add($"Day nha {building}");
        }

        if (!string.IsNullOrWhiteSpace(floor))
        {
            tags.Add($"Tang {floor}");
        }

        if (!string.IsNullOrWhiteSpace(function))
        {
            tags.Add(function);
        }

        if (!string.IsNullOrWhiteSpace(openHours))
        {
            tags.Add($"Gio hoat dong {openHours}");
        }

        tags.AddRange(roles);

        return tags
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string NormalizeRoomCode(string value)
    {
        var match = RoomCodePattern.Match(value.ToUpperInvariant());
        if (!match.Success)
        {
            return value.Trim().ToUpperInvariant();
        }

        return $"{match.Groups[1].Value.ToUpperInvariant()}.{match.Groups[2].Value}";
    }

    private static string NormalizeRoomKey(string value)
    {
        return NormalizeRoomCode(value)
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace(".", string.Empty, StringComparison.Ordinal)
            .Trim()
            .ToUpperInvariant();
    }

    private static string NormalizeText(string value)
    {
        return value
            .Normalize(NormalizationForm.FormD)
            .Where(ch => CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            .Aggregate(new StringBuilder(), (builder, ch) => builder.Append(ch))
            .ToString()
            .Replace('\u0111', 'd')
            .Replace('\u0110', 'D')
            .Trim()
            .ToLowerInvariant();
    }

    private static string? ExtractBuilding(string code, string displayName)
    {
        var match = RoomCodePattern.Match(code);
        if (!match.Success)
        {
            match = RoomCodePattern.Match(displayName);
        }

        return match.Success ? match.Groups[1].Value.ToUpperInvariant() : null;
    }

    private static string? ExtractFloor(string code, string displayName)
    {
        var match = RoomCodePattern.Match(code);
        if (!match.Success)
        {
            match = RoomCodePattern.Match(displayName);
        }

        return match.Success ? match.Groups[2].Value[0].ToString() : null;
    }

    public record FacilityRoomDto(
        string Code,
        string Name,
        string Function,
        string? OpenHours,
        string Node,
        string? Building,
        string? Floor,
        string Status,
        bool Restricted,
        IReadOnlyList<string> Roles,
        IReadOnlyList<string> Tags);
}
