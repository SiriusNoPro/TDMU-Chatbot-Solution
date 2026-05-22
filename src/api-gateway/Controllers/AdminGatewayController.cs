using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using api_gateway.Services;
using Microsoft.AspNetCore.Mvc;

namespace api_gateway.Controllers;

[ApiController]
[Route("api")]
public class AdminGatewayController : ControllerBase
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly GatewayJsonStore _store;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private static readonly JsonObject DefaultSettings = new()
    {
        ["general"] = new JsonObject
        {
            ["systemName"] = "TDMU AI Chatbot",
            ["shortDescription"] = "Trợ lý số hỗ trợ sinh viên, giảng viên và công tác quản trị tại TDMU.",
            ["defaultLanguage"] = "vi",
            ["timezone"] = "Asia/Ho_Chi_Minh",
            ["maintenanceMode"] = false,
        },
        ["security"] = new JsonObject
        {
            ["requireMfa"] = true,
            ["sessionTimeoutMinutes"] = 120,
            ["maxFailedAttempts"] = 5,
            ["allowSso"] = true,
        },
        ["integrations"] = new JsonArray(
            Integration("identity", "Identity Service", "api-gateway", "CONNECTED", "Vừa xong"),
            Integration("content", "Content Service", "api-gateway", "CONNECTED", "Vừa xong"),
            Integration("schedule", "Schedule Service", "api-gateway", "DEGRADED", "10 phút trước"),
            Integration("support", "Support Service", "api-gateway", "CONNECTED", "Vừa xong"),
            Integration("map", "Map Service", "api-gateway", "CONNECTED", "Vừa xong")
        )
    };

    public AdminGatewayController(HttpClient http, IConfiguration config, GatewayJsonStore store)
    {
        _http = http;
        _config = config;
        _store = store;
    }

    [HttpGet("identity/sso/providers")]
    public IActionResult GetSsoProviders()
        => Ok(new[]
        {
            new { code = "MICROSOFT", name = "Microsoft Entra ID", enabled = true },
            new { code = "GOOGLE_WORKSPACE", name = "Google Workspace", enabled = true },
        });

    [HttpGet("identity/sso/start")]
    public IActionResult StartSso([FromQuery] string provider = "MICROSOFT")
        => Ok(new
        {
            provider,
            loginUrl = $"/api/identity/sso/callback?provider={Uri.EscapeDataString(provider)}",
            message = "API Gateway đã sẵn sàng cho luồng SSO. Chỉ cần cấu hình callback backend thật."
        });

    [HttpGet("identity/sso/callback")]
    public IActionResult SsoCallback([FromQuery] string provider = "MICROSOFT", [FromQuery] string? code = null)
        => Ok(new { provider, code, status = "READY", message = "Đã vào callback SSO stub trên API Gateway." });

    [HttpGet("admin/content/pages")]
    public async Task<IActionResult> GetAdminPages(CancellationToken cancellationToken)
        => Ok(await SeededListAsync("admin-content-pages", () => FetchDownstreamArrayAsync("Content", "/admin/pages", cancellationToken), cancellationToken));

    [HttpPost("admin/content/pages")]
    public async Task<IActionResult> CreateAdminPage([FromBody] JsonObject payload, CancellationToken cancellationToken)
        => Ok(await UpsertAsync("admin-content-pages", null, payload, cancellationToken));

    [HttpPut("admin/content/pages/{id}")]
    public async Task<IActionResult> UpdateAdminPage(string id, [FromBody] JsonObject payload, CancellationToken cancellationToken)
        => Ok(await UpsertAsync("admin-content-pages", id, payload, cancellationToken));

    [HttpDelete("admin/content/pages/{id}")]
    public async Task<IActionResult> DeleteAdminPage(string id, CancellationToken cancellationToken)
        => Ok(new { success = await DeleteAsync("admin-content-pages", id, cancellationToken) });

    [HttpGet("admin/content/faqs")]
    public async Task<IActionResult> GetAdminFaqs(CancellationToken cancellationToken)
        => Ok(await SeededListAsync("admin-content-faqs", () => FetchDownstreamArrayAsync("Content", "/admin/faqs", cancellationToken), cancellationToken));

    [HttpPost("admin/content/faqs")]
    public async Task<IActionResult> CreateAdminFaq([FromBody] JsonObject payload, CancellationToken cancellationToken)
        => Ok(await UpsertAsync("admin-content-faqs", null, payload, cancellationToken));

    [HttpPut("admin/content/faqs/{id}")]
    public async Task<IActionResult> UpdateAdminFaq(string id, [FromBody] JsonObject payload, CancellationToken cancellationToken)
        => Ok(await UpsertAsync("admin-content-faqs", id, payload, cancellationToken));

    [HttpDelete("admin/content/faqs/{id}")]
    public async Task<IActionResult> DeleteAdminFaq(string id, CancellationToken cancellationToken)
        => Ok(new { success = await DeleteAsync("admin-content-faqs", id, cancellationToken) });

    [HttpGet("admin/content/procedures")]
    public async Task<IActionResult> GetAdminProcedures(CancellationToken cancellationToken)
        => Ok(await SeededListAsync("admin-content-procedures", () => FetchDownstreamArrayAsync("Content", "/admin/procedures", cancellationToken), cancellationToken));

    [HttpPost("admin/content/procedures")]
    public async Task<IActionResult> CreateAdminProcedure([FromBody] JsonObject payload, CancellationToken cancellationToken)
        => Ok(await UpsertAsync("admin-content-procedures", null, payload, cancellationToken));

    [HttpPut("admin/content/procedures/{id}")]
    public async Task<IActionResult> UpdateAdminProcedure(string id, [FromBody] JsonObject payload, CancellationToken cancellationToken)
        => Ok(await UpsertAsync("admin-content-procedures", id, payload, cancellationToken));

    [HttpDelete("admin/content/procedures/{id}")]
    public async Task<IActionResult> DeleteAdminProcedure(string id, CancellationToken cancellationToken)
        => Ok(new { success = await DeleteAsync("admin-content-procedures", id, cancellationToken) });

    [HttpGet("admin/map/nodes")]
    public async Task<IActionResult> GetAdminMapNodes(CancellationToken cancellationToken)
        => Ok(await SeededListAsync("admin-map-nodes", () => FetchDownstreamArrayAsync("Map", "/nodes", cancellationToken), cancellationToken));

    [HttpPost("admin/map/nodes")]
    public async Task<IActionResult> CreateAdminMapNode([FromBody] JsonObject payload, CancellationToken cancellationToken)
        => Ok(await UpsertAsync("admin-map-nodes", null, payload, cancellationToken));

    [HttpPut("admin/map/nodes/{id}")]
    public async Task<IActionResult> UpdateAdminMapNode(string id, [FromBody] JsonObject payload, CancellationToken cancellationToken)
        => Ok(await UpsertAsync("admin-map-nodes", id, payload, cancellationToken));

    [HttpDelete("admin/map/nodes/{id}")]
    public async Task<IActionResult> DeleteAdminMapNode(string id, CancellationToken cancellationToken)
        => Ok(new { success = await DeleteAsync("admin-map-nodes", id, cancellationToken) });

    [HttpGet("admin/map/edges")]
    public async Task<IActionResult> GetAdminMapEdges(CancellationToken cancellationToken)
        => Ok(await SeededListAsync("admin-map-edges", () => FetchDownstreamArrayAsync("Map", "/edges", cancellationToken), cancellationToken));

    [HttpPost("admin/map/edges")]
    public async Task<IActionResult> CreateAdminMapEdge([FromBody] JsonObject payload, CancellationToken cancellationToken)
        => Ok(await UpsertAsync("admin-map-edges", null, payload, cancellationToken));

    [HttpPut("admin/map/edges/{id}")]
    public async Task<IActionResult> UpdateAdminMapEdge(string id, [FromBody] JsonObject payload, CancellationToken cancellationToken)
        => Ok(await UpsertAsync("admin-map-edges", id, payload, cancellationToken));

    [HttpDelete("admin/map/edges/{id}")]
    public async Task<IActionResult> DeleteAdminMapEdge(string id, CancellationToken cancellationToken)
        => Ok(new { success = await DeleteAsync("admin-map-edges", id, cancellationToken) });

    [HttpGet("admin/map/poi-rooms")]
    public async Task<IActionResult> GetAdminPoiRooms(CancellationToken cancellationToken)
        => Ok(await SeededListAsync("admin-map-poi-rooms", () => SeedPoiRoomsAsync(cancellationToken), cancellationToken));

    [HttpPost("admin/map/poi-rooms")]
    public async Task<IActionResult> CreateAdminPoiRoom([FromBody] JsonObject payload, CancellationToken cancellationToken)
        => Ok(await UpsertAsync("admin-map-poi-rooms", null, payload, cancellationToken));

    [HttpPut("admin/map/poi-rooms/{id}")]
    public async Task<IActionResult> UpdateAdminPoiRoom(string id, [FromBody] JsonObject payload, CancellationToken cancellationToken)
        => Ok(await UpsertAsync("admin-map-poi-rooms", id, payload, cancellationToken));

    [HttpDelete("admin/map/poi-rooms/{id}")]
    public async Task<IActionResult> DeleteAdminPoiRoom(string id, CancellationToken cancellationToken)
        => Ok(new { success = await DeleteAsync("admin-map-poi-rooms", id, cancellationToken) });

    [HttpGet("admin/schedule/entries")]
    public async Task<IActionResult> GetAdminScheduleEntries(CancellationToken cancellationToken)
        => Ok(await SeededListAsync("admin-schedule-entries", () => FetchDownstreamArrayAsync("Schedule", "/entries", cancellationToken), cancellationToken));

    [HttpPost("admin/schedule/entries")]
    public async Task<IActionResult> CreateAdminScheduleEntry([FromBody] JsonObject payload, CancellationToken cancellationToken)
        => Ok(await UpsertAsync("admin-schedule-entries", null, payload, cancellationToken));

    [HttpPut("admin/schedule/entries/{id}")]
    public async Task<IActionResult> UpdateAdminScheduleEntry(string id, [FromBody] JsonObject payload, CancellationToken cancellationToken)
        => Ok(await UpsertAsync("admin-schedule-entries", id, payload, cancellationToken));

    [HttpDelete("admin/schedule/entries/{id}")]
    public async Task<IActionResult> DeleteAdminScheduleEntry(string id, CancellationToken cancellationToken)
        => Ok(new { success = await DeleteAsync("admin-schedule-entries", id, cancellationToken) });

    [HttpGet("admin/support/tickets")]
    public async Task<IActionResult> GetAdminTickets(CancellationToken cancellationToken)
        => Ok(await SeededListAsync("admin-support-tickets", () => FetchDownstreamArrayAsync("Support", "/tickets", cancellationToken), cancellationToken));

    [HttpPut("admin/support/tickets/{id}/workflow")]
    public async Task<IActionResult> UpdateAdminTicketWorkflow(string id, [FromBody] JsonObject payload, CancellationToken cancellationToken)
        => Ok(await UpsertAsync("admin-support-tickets", id, payload, cancellationToken));

    [HttpPost("admin/support/tickets/{id}/replies")]
    public async Task<IActionResult> CreateAdminTicketReply(string id, [FromBody] JsonObject payload, CancellationToken cancellationToken)
    {
        payload["id"] = payload["id"]?.GetValue<string>() ?? $"reply-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
        payload["ticketId"] = id;
        payload["createdAt"] = DateTimeOffset.UtcNow.ToString("O");
        var saved = await AppendAsync($"admin-support-ticket-replies-{WebUtility.UrlEncode(id)}", payload, cancellationToken);
        return Ok(saved);
    }

    [HttpGet("admin/support/feedbacks")]
    public async Task<IActionResult> GetAdminFeedbacks(CancellationToken cancellationToken)
        => Ok(await SeededListAsync("admin-support-feedbacks", () => FetchDownstreamArrayAsync("Support", "/feedbacks", cancellationToken), cancellationToken));

    [HttpPut("admin/support/feedbacks/{id}/workflow")]
    public async Task<IActionResult> UpdateAdminFeedbackWorkflow(string id, [FromBody] JsonObject payload, CancellationToken cancellationToken)
        => Ok(await UpsertAsync("admin-support-feedbacks", id, payload, cancellationToken));

    [HttpPost("admin/support/feedbacks/{id}/replies")]
    public async Task<IActionResult> CreateAdminFeedbackReply(string id, [FromBody] JsonObject payload, CancellationToken cancellationToken)
    {
        payload["id"] = payload["id"]?.GetValue<string>() ?? $"reply-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
        payload["feedbackId"] = id;
        payload["createdAt"] = DateTimeOffset.UtcNow.ToString("O");
        var saved = await AppendAsync($"admin-support-feedback-replies-{WebUtility.UrlEncode(id)}", payload, cancellationToken);
        return Ok(saved);
    }

    [HttpGet("admin/reports")]
    public async Task<IActionResult> GetAdminReports([FromQuery] string range = "7d", [FromQuery] string module = "all", [FromQuery] string role = "all", CancellationToken cancellationToken = default)
        => Ok(await BuildReportRowsAsync(range, module, role, cancellationToken));

    [HttpPost("admin/reports/export/json")]
    public async Task<IActionResult> ExportJson([FromBody] JsonNode? body, CancellationToken cancellationToken)
    {
        var rows = await ResolveReportRowsAsync(body, cancellationToken);
        var filename = GetString(body, "filename") ?? $"tdmu-report-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json";
        var content = JsonSerializer.Serialize(rows, JsonOptions);
        return File(Encoding.UTF8.GetBytes(content), "application/json", filename);
    }

    [HttpPost("admin/reports/export/csv")]
    public async Task<IActionResult> ExportCsv([FromBody] JsonNode? body, CancellationToken cancellationToken)
    {
        var rows = await ResolveReportRowsAsync(body, cancellationToken);
        var filename = GetString(body, "filename") ?? $"tdmu-report-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv";
        var content = ToCsv(rows);
        return File(Encoding.UTF8.GetBytes(content), "text/csv", filename);
    }

    [HttpPost("admin/reports/export/pdf")]
    public async Task<IActionResult> ExportPdf([FromBody] JsonNode? body, CancellationToken cancellationToken)
    {
        var rows = await ResolveReportRowsAsync(body, cancellationToken);
        var filename = GetString(body, "filename") ?? $"tdmu-report-{DateTime.UtcNow:yyyyMMdd-HHmmss}.pdf";
        var builder = new StringBuilder();
        builder.AppendLine("TDMU REPORT");
        builder.AppendLine(new string('=', 48));
        foreach (var row in rows)
        {
            builder.AppendLine($"- {GetString(row, "metric")}: {GetString(row, "value")} {GetString(row, "unit")}");
        }
        return File(Encoding.UTF8.GetBytes(builder.ToString()), "application/pdf", filename);
    }

    [HttpGet("admin/settings")]
    public async Task<IActionResult> GetAdminSettings(CancellationToken cancellationToken)
    {
        var current = await _store.LoadObjectAsync("admin-settings", cancellationToken);
        if (current is null)
        {
            current = GatewayJsonStore.Clone(DefaultSettings);
            await _store.SaveObjectAsync("admin-settings", current, cancellationToken);
        }
        return Ok(current);
    }

    [HttpPut("admin/settings")]
    public async Task<IActionResult> SaveAdminSettings([FromBody] JsonObject payload, CancellationToken cancellationToken)
    {
        await _store.SaveObjectAsync("admin-settings", payload, cancellationToken);
        return Ok(payload);
    }

    [HttpPost("admin/settings/restore-defaults")]
    public async Task<IActionResult> RestoreAdminSettings(CancellationToken cancellationToken)
    {
        var settings = GatewayJsonStore.Clone(DefaultSettings);
        await _store.SaveObjectAsync("admin-settings", settings, cancellationToken);
        return Ok(settings);
    }

    [HttpPost("admin/settings/integrations/{id}/test")]
    public async Task<IActionResult> TestIntegration(string id, CancellationToken cancellationToken)
    {
        var settings = await _store.LoadObjectAsync("admin-settings", cancellationToken) ?? GatewayJsonStore.Clone(DefaultSettings);
        var integrations = settings["integrations"] as JsonArray ?? new JsonArray();
        JsonObject? found = null;
        foreach (var item in integrations)
        {
            if (item is not JsonObject integration) continue;
            if (!string.Equals(GetString(integration, "id"), id, StringComparison.OrdinalIgnoreCase)) continue;
            found = integration;
            break;
        }

        if (found is null)
        {
            found = Integration(id, id, "api-gateway", "DEGRADED", "Chưa kiểm tra");
            integrations.Add(found);
            settings["integrations"] = integrations;
        }

        var baseUrl = _config[$"Downstream:{Capitalize(id)}"] ?? _config[$"Downstream:{id}"];
        var ok = await PingAsync(baseUrl, cancellationToken);
        found["status"] = ok ? "CONNECTED" : "DEGRADED";
        found["lastSync"] = ok ? "Vừa xong" : "Không kết nối được";
        await _store.SaveObjectAsync("admin-settings", settings, cancellationToken);
        return Ok(found);
    }

    private async Task<List<JsonObject>> SeededListAsync(string storeName, Func<Task<List<JsonObject>>> seedFactory, CancellationToken cancellationToken)
    {
        var items = await _store.LoadListAsync(storeName, cancellationToken);
        if (items.Count > 0) return items;

        items = await seedFactory();
        if (items.Count > 0)
        {
            await _store.SaveListAsync(storeName, items, cancellationToken);
        }
        return items;
    }

    private async Task<JsonObject> UpsertAsync(string storeName, string? explicitId, JsonObject payload, CancellationToken cancellationToken)
    {
        var items = await _store.LoadListAsync(storeName, cancellationToken);
        var id = explicitId ?? GetString(payload, "id") ?? CreateId(storeName);
        payload["id"] = id;
        payload["updatedAt"] = DateTimeOffset.UtcNow.ToString("O");
        payload["createdAt"] ??= DateTimeOffset.UtcNow.ToString("O");
        payload["source"] = "api-gateway";

        var index = items.FindIndex(item => string.Equals(GetString(item, "id"), id, StringComparison.OrdinalIgnoreCase));
        JsonObject saved;
        if (index >= 0)
        {
            saved = Merge(items[index], payload);
            items[index] = saved;
        }
        else
        {
            saved = GatewayJsonStore.Clone(payload);
            items.Insert(0, saved);
        }

        await _store.SaveListAsync(storeName, items, cancellationToken);
        return saved;
    }

    private async Task<JsonObject> AppendAsync(string storeName, JsonObject payload, CancellationToken cancellationToken)
    {
        var items = await _store.LoadListAsync(storeName, cancellationToken);
        var saved = GatewayJsonStore.Clone(payload);
        items.Add(saved);
        await _store.SaveListAsync(storeName, items, cancellationToken);
        return saved;
    }

    private async Task<bool> DeleteAsync(string storeName, string id, CancellationToken cancellationToken)
    {
        var items = await _store.LoadListAsync(storeName, cancellationToken);
        var removed = items.RemoveAll(item => string.Equals(GetString(item, "id"), id, StringComparison.OrdinalIgnoreCase));
        await _store.SaveListAsync(storeName, items, cancellationToken);
        return removed > 0;
    }

    private async Task<List<JsonObject>> SeedPoiRoomsAsync(CancellationToken cancellationToken)
    {
        var nodes = await FetchDownstreamArrayAsync("Map", "/nodes", cancellationToken);
        return nodes
            .Select(node =>
            {
                var properties = node["properties"] as JsonObject;
                var (lat, lng) = GetCoordinates(node);

                return new JsonObject
                {
                    ["id"] = GetString(node, "id") ?? GetString(properties, "id") ?? CreateId("poi"),
                    ["name"] = GetString(node, "name") ?? GetString(node, "code") ?? GetString(properties, "name", "title", "label", "code") ?? "POI",
                    ["type"] = GetString(node, "type") ?? GetString(properties, "type", "category") ?? "ROOM",
                    ["description"] = GetString(node, "description") ?? GetString(node, "label") ?? GetString(properties, "description", "label") ?? string.Empty,
                    ["lat"] = lat,
                    ["lng"] = lng,
                };
            })
            .ToList();
    }

    private async Task<List<JsonObject>> FetchDownstreamArrayAsync(string downstreamKey, string relativePath, CancellationToken cancellationToken)
    {
        var baseUrl = _config[$"Downstream:{downstreamKey}"]?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(baseUrl)) return [];

        try
        {
            using var response = await _http.GetAsync($"{baseUrl}{relativePath}", cancellationToken);
            if (!response.IsSuccessStatusCode) return [];
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var node = await JsonNode.ParseAsync(stream, cancellationToken: cancellationToken);
            return ExtractRows(node)
                .Select(item => EnsureId(item, CreateId(downstreamKey)))
                .ToList();
        }
        catch
        {
            return [];
        }
    }

    private async Task<List<JsonObject>> BuildReportRowsAsync(string range, string module, string role, CancellationToken cancellationToken)
    {
        var metrics = new List<JsonObject>();

        async Task<int> CountAsync(string scope, Func<Task<List<JsonObject>>> factory)
            => (await SeededListAsync(scope, factory, cancellationToken)).Count;

        var contentPages = await CountAsync("admin-content-pages", () => FetchDownstreamArrayAsync("Content", "/admin/pages", cancellationToken));
        var faqs = await CountAsync("admin-content-faqs", () => FetchDownstreamArrayAsync("Content", "/admin/faqs", cancellationToken));
        var procedures = await CountAsync("admin-content-procedures", () => FetchDownstreamArrayAsync("Content", "/admin/procedures", cancellationToken));
        var nodes = await CountAsync("admin-map-nodes", () => FetchDownstreamArrayAsync("Map", "/nodes", cancellationToken));
        var tickets = await CountAsync("admin-support-tickets", () => FetchDownstreamArrayAsync("Support", "/tickets", cancellationToken));
        var feedbacks = await CountAsync("admin-support-feedbacks", () => FetchDownstreamArrayAsync("Support", "/feedbacks", cancellationToken));
        var schedules = await CountAsync("admin-schedule-entries", () => FetchDownstreamArrayAsync("Schedule", "/entries", cancellationToken));
        var users = (await FetchDownstreamArrayAsync("Identity", "/access-control/users", cancellationToken)).Count;

        metrics.Add(Metric("Nội dung quản trị", contentPages, "bản ghi", "content", range, role));
        metrics.Add(Metric("FAQ & thủ tục", faqs + procedures, "bản ghi", "content", range, role));
        metrics.Add(Metric("Node bản đồ", nodes, "node", "map", range, role));
        metrics.Add(Metric("Lịch học", schedules, "lich", "schedule", range, role));
        metrics.Add(Metric("Ticket hỗ trợ", tickets, "ticket", "support", range, role));
        metrics.Add(Metric("Phản hồi hệ thống", feedbacks, "phan hoi", "support", range, role));
        metrics.Add(Metric("Tài khoản", users, "tài khoản", "identity", range, role));

        if (!string.Equals(module, "all", StringComparison.OrdinalIgnoreCase))
        {
            metrics = metrics.Where(item => string.Equals(GetString(item, "module"), module, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return metrics;
    }

    private async Task<List<JsonObject>> ResolveReportRowsAsync(JsonNode? body, CancellationToken cancellationToken)
    {
        if (body is JsonArray directRows && directRows.Count > 0)
        {
            return directRows.Select(item => item as JsonObject).Where(item => item is not null).Select(item => GatewayJsonStore.Clone(item!)).ToList();
        }

        if (body is JsonObject obj && obj["rows"] is JsonArray rows && rows.Count > 0)
        {
            return rows.Select(item => item as JsonObject).Where(item => item is not null).Select(item => GatewayJsonStore.Clone(item!)).ToList();
        }

        var filters = body?["filters"] as JsonObject;
        return await BuildReportRowsAsync(
            GetString(filters, "range") ?? "7d",
            GetString(filters, "module") ?? "all",
            GetString(filters, "role") ?? "all",
            cancellationToken);
    }

    private static List<JsonObject> ExtractRows(JsonNode? node)
    {
        if (node is JsonArray array)
        {
            return array.Select(item => item as JsonObject).Where(item => item is not null).Select(item => GatewayJsonStore.Clone(item!)).ToList();
        }

        if (node is JsonObject obj)
        {
            foreach (var key in new[] { "items", "data", "results", "value", "records", "features" })
            {
                if (obj[key] is JsonArray wrapped)
                {
                    return wrapped.Select(item => item as JsonObject).Where(item => item is not null).Select(item => GatewayJsonStore.Clone(item!)).ToList();
                }
            }
        }

        return [];
    }

    private static JsonObject EnsureId(JsonObject item, string fallback)
    {
        item["id"] ??= GetString(item, "code") ?? GetString(item, "name") ?? fallback;
        return item;
    }

    private static JsonObject Merge(JsonObject current, JsonObject update)
    {
        var merged = GatewayJsonStore.Clone(current);
        foreach (var pair in update)
        {
            merged[pair.Key] = pair.Value?.DeepClone();
        }
        return merged;
    }

    private async Task<bool> PingAsync(string? baseUrl, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(baseUrl)) return false;
        try
        {
            using var response = await _http.GetAsync(baseUrl, cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    private static string? GetString(JsonNode? node, params string[] names)
    {
        if (node is JsonObject obj)
        {
            foreach (var name in names)
            {
                var value = obj[name];
                if (value is null) continue;
                return JsonNodeToString(value);
            }
            return null;
        }

        return JsonNodeToString(node);
    }

    private static string? JsonNodeToString(JsonNode? value)
    {
        if (value is null) return null;
        try
        {
            return value.GetValue<string?>();
        }
        catch
        {
            var raw = value.ToJsonString();
            return raw.Trim('"');
        }
    }

    private static decimal? GetDecimalNode(JsonObject? obj, params string[] names)
    {
        if (obj is null) return null;

        foreach (var name in names)
        {
            var value = obj[name];
            var parsed = GetDecimalNode(value);
            if (parsed.HasValue) return parsed;
        }
        return null;
    }

    private static decimal? GetDecimalNode(JsonNode? value)
    {
        if (value is null) return null;

        if (value is JsonValue jsonValue)
        {
            if (jsonValue.TryGetValue<decimal>(out var decimalValue)) return decimalValue;
            if (jsonValue.TryGetValue<double>(out var doubleValue)) return Convert.ToDecimal(doubleValue, CultureInfo.InvariantCulture);
            if (jsonValue.TryGetValue<float>(out var floatValue)) return Convert.ToDecimal(floatValue, CultureInfo.InvariantCulture);
            if (jsonValue.TryGetValue<long>(out var longValue)) return longValue;
            if (jsonValue.TryGetValue<int>(out var intValue)) return intValue;
        }

        var raw = JsonNodeToString(value);
        if (string.IsNullOrWhiteSpace(raw)) return null;

        if (decimal.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var invariantParsed)) return invariantParsed;
        if (decimal.TryParse(raw, NumberStyles.Float, CultureInfo.CurrentCulture, out var currentParsed)) return currentParsed;

        return null;
    }

    private static (decimal lat, decimal lng) GetCoordinates(JsonObject node)
    {
        var lat = GetDecimalNode(node, "lat", "latitude")
            ?? GetDecimalNode(node["properties"] as JsonObject, "lat", "latitude");
        var lng = GetDecimalNode(node, "lng", "longitude", "lon")
            ?? GetDecimalNode(node["properties"] as JsonObject, "lng", "longitude", "lon");

        if (lat.HasValue && lng.HasValue)
        {
            return (lat.Value, lng.Value);
        }

        if (node["geometry"] is JsonObject geometry && geometry["coordinates"] is JsonArray coordinates && coordinates.Count >= 2)
        {
            var geoLng = GetDecimalNode(coordinates[0]);
            var geoLat = GetDecimalNode(coordinates[1]);
            if (geoLat.HasValue && geoLng.HasValue)
            {
                return (geoLat.Value, geoLng.Value);
            }
        }

        return (lat ?? 0, lng ?? 0);
    }

    private static string CreateId(string prefix)
        => $"{prefix}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}-{Guid.NewGuid():N}";

    private static string Capitalize(string value)
        => string.IsNullOrWhiteSpace(value) ? value : char.ToUpperInvariant(value[0]) + value[1..];

    private static JsonObject Metric(string metric, int value, string unit, string module, string range, string role)
        => new()
        {
            ["metric"] = metric,
            ["value"] = value,
            ["unit"] = unit,
            ["module"] = module,
            ["range"] = range,
            ["role"] = role,
            ["generatedAt"] = DateTimeOffset.UtcNow.ToString("O"),
        };

    private static JsonObject Integration(string id, string name, string source, string status, string lastSync)
        => new()
        {
            ["id"] = id,
            ["name"] = name,
            ["source"] = source,
            ["status"] = status,
            ["lastSync"] = lastSync,
        };

    private static string ToCsv(IEnumerable<JsonObject> rows)
    {
        var items = rows.ToList();
        if (items.Count == 0) return string.Empty;

        var headers = items
            .SelectMany(row => row.Select(pair => pair.Key))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        static string Escape(string? value) => $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";

        var builder = new StringBuilder();
        builder.AppendLine(string.Join(',', headers));
        foreach (var row in items)
        {
            var values = headers.Select(header => Escape(GetString(row, header) ?? row[header]?.ToJsonString().Trim('"')));
            builder.AppendLine(string.Join(',', values));
        }

        return builder.ToString();
    }
}
