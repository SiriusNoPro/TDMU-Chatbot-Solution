using System.Text.Json;
using System.Text.Json.Nodes;

namespace api_gateway.Services;

public sealed class GatewayJsonStore
{
    private readonly string _root;
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public GatewayJsonStore(IWebHostEnvironment env)
    {
        _root = Path.Combine(env.ContentRootPath, "App_Data", "gateway-store");
        Directory.CreateDirectory(_root);
    }

    private string GetPath(string name) => Path.Combine(_root, $"{name}.json");

    public async Task<List<JsonObject>> LoadListAsync(string name, CancellationToken cancellationToken = default)
    {
        var path = GetPath(name);
        if (!File.Exists(path)) return [];

        await using var stream = File.OpenRead(path);
        var node = await JsonNode.ParseAsync(stream, cancellationToken: cancellationToken);
        if (node is not JsonArray array) return [];

        return array
            .Select(item => item as JsonObject)
            .Where(item => item is not null)
            .Select(item => Clone(item!))
            .ToList();
    }

    public async Task SaveListAsync(string name, IEnumerable<JsonObject> items, CancellationToken cancellationToken = default)
    {
        var path = GetPath(name);
        var array = new JsonArray(items.Select(item => (JsonNode?)Clone(item)).ToArray());
        await File.WriteAllTextAsync(path, array.ToJsonString(Options), cancellationToken);
    }

    public async Task<JsonObject?> LoadObjectAsync(string name, CancellationToken cancellationToken = default)
    {
        var path = GetPath(name);
        if (!File.Exists(path)) return null;

        await using var stream = File.OpenRead(path);
        var node = await JsonNode.ParseAsync(stream, cancellationToken: cancellationToken);
        return node is JsonObject obj ? Clone(obj) : null;
    }

    public async Task SaveObjectAsync(string name, JsonObject value, CancellationToken cancellationToken = default)
    {
        var path = GetPath(name);
        await File.WriteAllTextAsync(path, Clone(value).ToJsonString(Options), cancellationToken);
    }

    public static JsonObject Clone(JsonObject value)
        => JsonNode.Parse(value.ToJsonString())!.AsObject();
}
