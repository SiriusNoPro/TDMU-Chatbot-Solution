using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using map_service.Models;

namespace map_service.Services;

public sealed class MapAdminService
{
    private readonly MapGraph _graph;
    private readonly CampusMapStorage _storage;
    private readonly RouteGeoJsonSource _routeSource;
    private readonly ILogger<MapAdminService> _logger;

    public MapAdminService(MapGraph graph, CampusMapStorage storage, RouteGeoJsonSource routeSource, ILogger<MapAdminService> logger)
    {
        _graph = graph;
        _storage = storage;
        _routeSource = routeSource;
        _logger = logger;
    }

    public Task<object> GetDatasetAsync()
    {
        var root = LoadRoot();
        var features = EnsureFeatures(root);
        var visibleCampus = new JsonArray();
        var hiddenPoints = new JsonArray();
        var hiddenRouteLines = new JsonArray();

        foreach (var feature in features)
        {
            if (feature is not JsonObject featureObject)
            {
                continue;
            }

            var geometryType = GetGeometryType(featureObject);
            if (string.Equals(geometryType, "Point", StringComparison.OrdinalIgnoreCase))
            {
                hiddenPoints.Add(featureObject.DeepClone());
            }
            else if (string.Equals(geometryType, "LineString", StringComparison.OrdinalIgnoreCase))
            {
                hiddenRouteLines.Add(featureObject.DeepClone());
            }
            else
            {
                visibleCampus.Add(featureObject.DeepClone());
            }
        }

        var nodes = _graph.Nodes.Values
            .OrderBy(node => node.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(node => node.Id, StringComparer.OrdinalIgnoreCase)
            .Select(ToNodePayload)
            .ToList();

        return Task.FromResult<object>(new
        {
            source = _graph.SourceName,
            counts = new
            {
                visibleCampus = visibleCampus.Count,
                hiddenPoints = hiddenPoints.Count,
                hiddenRouteLines = hiddenRouteLines.Count,
                nodes = nodes.Count,
                edges = _graph.Edges.Count
            },
            layers = new
            {
                visibleCampus = new { type = "FeatureCollection", features = visibleCampus },
                hiddenPoints = new { type = "FeatureCollection", features = hiddenPoints },
                hiddenRouteLines = new { type = "FeatureCollection", features = hiddenRouteLines }
            },
            nodes
        });
    }

    public Task<IReadOnlyList<object>> GetNodesAsync(string? type = null)
    {
        var items = _graph.Nodes.Values
            .Where(node => string.IsNullOrWhiteSpace(type) || string.Equals(node.Type, type, StringComparison.OrdinalIgnoreCase))
            .OrderBy(node => node.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(node => node.Id, StringComparer.OrdinalIgnoreCase)
            .Select(ToNodePayload)
            .ToList();

        return Task.FromResult<IReadOnlyList<object>>(items);
    }

    public Task<IReadOnlyList<object>> GetPoiRoomsAsync()
    {
        var allowedTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ROOM", "POI", "OFFICE", "SERVICE", "BUILDING", "FLOOR"
        };

        var items = _graph.Nodes.Values
            .Where(node => allowedTypes.Contains(node.Type) || LooksLikeRoom(node))
            .OrderBy(node => node.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(node => node.Id, StringComparer.OrdinalIgnoreCase)
            .Select(ToPoiPayload)
            .ToList();

        return Task.FromResult<IReadOnlyList<object>>(items);
    }

    public Task<IReadOnlyList<object>> GetEdgesAsync()
    {
        var items = _graph.Edges
            .OrderBy(edge => edge.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(edge => edge.Id, StringComparer.OrdinalIgnoreCase)
            .Select(ToEdgePayload)
            .ToList();

        return Task.FromResult<IReadOnlyList<object>>(items);
    }

    public async Task<object> SaveNodeAsync(UpsertNodeRequest request)
    {
        EnsureWritable();
        ValidateCoordinates(request.Lat, request.Lng);

        var root = LoadRoot();
        var features = EnsureFeatures(root);
        var featureId = string.IsNullOrWhiteSpace(request.Id) ? CreateNodeSlug(request.Name) : request.Id.Trim();
        var existingIndex = FindPointFeatureIndex(features, request.Id ?? featureId);
        var feature = CreatePointFeature(featureId, request);

        if (existingIndex >= 0)
        {
            features[existingIndex] = feature;
            _logger.LogInformation("Updated map node {NodeId}", request.Id ?? featureId);
        }
        else
        {
            features.Add(feature);
            _logger.LogInformation("Created map node {NodeId}", featureId);
        }

        await PersistAsync(root);
        var savedNode = _graph.GetNode(request.Id)
            ?? _graph.GetNode(featureId)
            ?? _graph.Nodes.Values.FirstOrDefault(node => string.Equals(node.Name, request.Name, StringComparison.OrdinalIgnoreCase));

        return savedNode is null ? new { id = featureId, name = request.Name } : ToNodePayload(savedNode);
    }

    public async Task<bool> DeleteNodeAsync(string id)
    {
        EnsureWritable();

        var root = LoadRoot();
        var features = EnsureFeatures(root);
        var removed = false;
        for (var index = features.Count - 1; index >= 0; index -= 1)
        {
            if (features[index] is not JsonObject featureObject)
            {
                continue;
            }

            if (IsPointFeature(featureObject) && FeatureMatchesNodeId(featureObject, index, id))
            {
                features.RemoveAt(index);
                removed = true;
                continue;
            }

            if (IsLineFeature(featureObject) && EdgeTouchesNode(featureObject, id))
            {
                features.RemoveAt(index);
                removed = true;
            }
        }

        if (!removed)
        {
            return false;
        }

        await PersistAsync(root);
        return true;
    }

    public async Task<object> SaveEdgeAsync(string? edgeId, UpsertEdgeRequest request, string? name = null)
    {
        EnsureWritable();

        var fromNode = _graph.GetNode(request.FromNodeId) ?? throw new InvalidOperationException($"Node {request.FromNodeId} not found.");
        var toNode = _graph.GetNode(request.ToNodeId) ?? throw new InvalidOperationException($"Node {request.ToNodeId} not found.");
        if (fromNode.Id.Equals(toNode.Id, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("From node and to node must be different.");
        }

        var root = LoadRoot();
        var features = EnsureFeatures(root);
        var effectiveEdgeId = string.IsNullOrWhiteSpace(edgeId) ? CreateEdgeId(fromNode.Id, toNode.Id) : edgeId.Trim();
        var existingIndex = FindLineFeatureIndex(features, effectiveEdgeId, fromNode.Id, toNode.Id);
        var feature = CreateLineFeature(effectiveEdgeId, fromNode, toNode, request, name);

        if (existingIndex >= 0)
        {
            features[existingIndex] = feature;
            _logger.LogInformation("Updated map edge {EdgeId}", effectiveEdgeId);
        }
        else
        {
            features.Add(feature);
            _logger.LogInformation("Created map edge {EdgeId}", effectiveEdgeId);
        }

        await PersistAsync(root);
        var savedEdge = _graph.Edges.FirstOrDefault(edge => EdgeMatches(edge, fromNode.Id, toNode.Id) || Normalize(edge.Id) == Normalize(effectiveEdgeId));
        return savedEdge is null
            ? ToEdgePayload(new MapEdge(effectiveEdgeId, fromNode.Id, toNode.Id, request.Weight, name ?? effectiveEdgeId, request.Type ?? "WALKWAY", new List<double[]>(), request.Restricted, request.RestrictionReason, Array.Empty<string>()))
            : ToEdgePayload(savedEdge);
    }

    public async Task<bool> DeleteEdgeAsync(string edgeId)
    {
        EnsureWritable();

        var root = LoadRoot();
        var features = EnsureFeatures(root);
        var removed = false;
        for (var index = features.Count - 1; index >= 0; index -= 1)
        {
            if (features[index] is not JsonObject featureObject || !IsLineFeature(featureObject))
            {
                continue;
            }

            var featureId = Normalize(GetFeatureId(featureObject));
            var properties = featureObject["properties"] as JsonObject;
            var from = Normalize(GetString(properties, "from"));
            var to = Normalize(GetString(properties, "to"));
            var composite = Normalize(CreateEdgeId(from, to));
            if (featureId == Normalize(edgeId) || composite == Normalize(edgeId))
            {
                features.RemoveAt(index);
                removed = true;
            }
        }

        if (!removed)
        {
            return false;
        }

        await PersistAsync(root);
        return true;
    }

    private object ToPoiPayload(MapNode node) => new
    {
        id = node.Id,
        name = node.Name,
        type = node.Type,
        lat = node.Lat,
        lng = node.Lng,
        description = node.Description,
        roomStatus = "UNKNOWN"
    };

    private object ToNodePayload(MapNode node) => new
    {
        id = node.Id,
        name = node.Name,
        type = node.Type,
        lat = node.Lat,
        lng = node.Lng,
        description = node.Description,
        isRoutable = _graph.Adjacency.TryGetValue(node.Id, out var edges) && edges.Count > 0,
        restricted = node.Restricted,
        roles = node.Roles,
        createdAt = _graph.LastReloadedUtc,
        updatedAt = _graph.LastReloadedUtc
    };

    private object ToEdgePayload(MapEdge edge) => new
    {
        id = edge.Id,
        fromNodeId = edge.From,
        toNodeId = edge.To,
        distanceMeters = edge.Cost,
        weight = edge.Cost,
        name = edge.Name,
        type = edge.Type,
        restricted = edge.Restricted,
        restrictionReason = edge.RestrictionReason,
        roles = edge.Roles,
        geometry = edge.Geometry,
        createdAt = _graph.LastReloadedUtc,
        updatedAt = _graph.LastReloadedUtc
    };

    private static bool LooksLikeRoom(MapNode node)
        => node.Name.Any(char.IsDigit) || node.Name.Contains("phòng", StringComparison.OrdinalIgnoreCase) || node.Name.Contains("phong", StringComparison.OrdinalIgnoreCase);

    private static void ValidateCoordinates(double lat, double lng)
    {
        if (!double.IsFinite(lat) || !double.IsFinite(lng) || Math.Abs(lat) > 90 || Math.Abs(lng) > 180)
        {
            throw new ArgumentException("Invalid coordinates.");
        }
    }

    private void EnsureWritable()
    {
        if (_storage.IsReadOnly)
        {
            throw new InvalidOperationException("Current map source is read-only.");
        }
    }

    private JsonObject LoadRoot()
    {
        var root = JsonNode.Parse(_routeSource.Read()) as JsonObject ?? new JsonObject
        {
            ["type"] = "FeatureCollection",
            ["features"] = new JsonArray()
        };

        EnsureStablePointAliases(root);
        return root;
    }

    private static JsonArray EnsureFeatures(JsonObject root)
    {
        if (root["features"] is JsonArray features)
        {
            return features;
        }

        features = new JsonArray();
        root["type"] = "FeatureCollection";
        root["features"] = features;
        return features;
    }

    private async Task PersistAsync(JsonObject root)
    {
        EnsureStablePointAliases(root);
        var json = root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        _storage.Write(json);
        var refreshed = MapLoader.LoadGraphFromGeoJson(json, _logger, "mongo");
        _graph.Replace(refreshed);
        await Task.CompletedTask;
    }


    private void EnsureStablePointAliases(JsonObject root)
    {
        var features = EnsureFeatures(root);
        for (var index = 0; index < features.Count; index += 1)
        {
            if (features[index] is not JsonObject featureObject || !IsPointFeature(featureObject))
            {
                continue;
            }

            var properties = featureObject["properties"] as JsonObject ?? new JsonObject();
            featureObject["properties"] = properties;

            var currentNodeAlias = GetString(properties, "node");
            if (string.IsNullOrWhiteSpace(currentNodeAlias))
            {
                var resolvedNodeId = _graph.ResolveNodeId(GetFeatureId(featureObject))
                    ?? _graph.ResolveNodeId(GetString(properties, "parsed_from_name"))
                    ?? _graph.ResolveNodeId(GetString(properties, "name"))
                    ?? _graph.ResolveNodeId($"POINT_{index:D5}")
                    ?? $"POINT_{index:D5}";
                properties["node"] = resolvedNodeId;
            }

            if (string.IsNullOrWhiteSpace(GetString(properties, "parsed_from_name")) && !string.IsNullOrWhiteSpace(GetString(properties, "name")))
            {
                properties["parsed_from_name"] = GetString(properties, "name");
            }
        }
    }

    private int FindPointFeatureIndex(JsonArray features, string id)
    {
        for (var index = 0; index < features.Count; index += 1)
        {
            if (features[index] is JsonObject featureObject && IsPointFeature(featureObject) && FeatureMatchesNodeId(featureObject, index, id))
            {
                return index;
            }
        }

        return -1;
    }

    private int FindLineFeatureIndex(JsonArray features, string edgeId, string fromNodeId, string toNodeId)
    {
        for (var index = 0; index < features.Count; index += 1)
        {
            if (features[index] is not JsonObject featureObject || !IsLineFeature(featureObject))
            {
                continue;
            }

            var properties = featureObject["properties"] as JsonObject;
            var from = GetString(properties, "from");
            var to = GetString(properties, "to");
            var featureId = GetFeatureId(featureObject);
            if (Normalize(featureId) == Normalize(edgeId)
                || Normalize(CreateEdgeId(from, to)) == Normalize(edgeId)
                || (Normalize(from) == Normalize(fromNodeId) && Normalize(to) == Normalize(toNodeId))
                || (Normalize(from) == Normalize(toNodeId) && Normalize(to) == Normalize(fromNodeId)))
            {
                return index;
            }
        }

        return -1;
    }

    private bool FeatureMatchesNodeId(JsonObject featureObject, int featureIndex, string id)
    {
        var normalizedTarget = Normalize(id);
        var properties = featureObject["properties"] as JsonObject;
        var aliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            $"POINT_{featureIndex:D5}",
            $"FEATURE_{featureIndex:D5}"
        };

        var featureId = GetFeatureId(featureObject);
        if (!string.IsNullOrWhiteSpace(featureId))
        {
            aliases.Add(featureId);
        }

        foreach (var key in new[] { "name", "name ", "parsed_from_name", "node", "code", "room_number", "room_code" })
        {
            var value = GetString(properties, key);
            if (!string.IsNullOrWhiteSpace(value))
            {
                aliases.Add(value);
            }
        }

        var building = GetString(properties, "building");
        var roomCode = GetString(properties, "room_code");
        if (!string.IsNullOrWhiteSpace(building) && !string.IsNullOrWhiteSpace(roomCode))
        {
            aliases.Add($"{building}.{roomCode}");
        }

        return aliases.Any(alias => Normalize(alias) == normalizedTarget);
    }

    private bool EdgeTouchesNode(JsonObject featureObject, string nodeId)
    {
        var properties = featureObject["properties"] as JsonObject;
        var from = GetString(properties, "from");
        var to = GetString(properties, "to");
        var fromName = GetString(properties, "from_name");
        var toName = GetString(properties, "to_name");
        var normalizedTarget = Normalize(nodeId);

        return Normalize(from) == normalizedTarget
               || Normalize(to) == normalizedTarget
               || Normalize(fromName) == normalizedTarget
               || Normalize(toName) == normalizedTarget;
    }

    private static JsonObject CreatePointFeature(string featureId, UpsertNodeRequest request)
    {
        var properties = new JsonObject
        {
            ["name"] = string.IsNullOrWhiteSpace(request.Name) ? featureId : request.Name.Trim(),
            ["type"] = string.IsNullOrWhiteSpace(request.Type) ? "ROOM" : request.Type.Trim().ToUpperInvariant(),
            ["node"] = featureId,
            ["parsed_from_name"] = string.IsNullOrWhiteSpace(request.Name) ? featureId : request.Name.Trim()
        };

        if (!string.IsNullOrWhiteSpace(request.Description))
        {
            properties["description"] = request.Description.Trim();
            properties["chuc_nang"] = request.Description.Trim();
        }

        return new JsonObject
        {
            ["type"] = "Feature",
            ["id"] = featureId,
            ["geometry"] = new JsonObject
            {
                ["type"] = "Point",
                ["coordinates"] = new JsonArray(request.Lng, request.Lat)
            },
            ["properties"] = properties
        };
    }

    private static JsonObject CreateLineFeature(string edgeId, MapNode fromNode, MapNode toNode, UpsertEdgeRequest request, string? name)
        => new()
        {
            ["type"] = "Feature",
            ["id"] = edgeId,
            ["geometry"] = new JsonObject
            {
                ["type"] = "LineString",
                ["coordinates"] = new JsonArray(
                    new JsonArray(fromNode.Lng, fromNode.Lat),
                    new JsonArray(toNode.Lng, toNode.Lat))
            },
            ["properties"] = new JsonObject
            {
                ["edge_id"] = edgeId,
                ["name"] = string.IsNullOrWhiteSpace(name) ? $"{fromNode.Name} -> {toNode.Name}" : name,
                ["type"] = string.IsNullOrWhiteSpace(request.Type) ? "WALKWAY" : request.Type,
                ["edge_type"] = string.IsNullOrWhiteSpace(request.Type) ? "WALKWAY" : request.Type,
                ["from"] = fromNode.Id,
                ["to"] = toNode.Id,
                ["from_name"] = fromNode.Name,
                ["to_name"] = toNode.Name,
                ["weight"] = request.Weight <= 0 ? MapLoader.HaversineMeters(new[] { fromNode.Lat, fromNode.Lng }, new[] { toNode.Lat, toNode.Lng }) : request.Weight,
                ["restricted"] = request.Restricted,
                ["restriction_reason"] = string.IsNullOrWhiteSpace(request.RestrictionReason) ? null : request.RestrictionReason.Trim(),
                ["bidirectional"] = true,
                ["graph_ready"] = true
            }
        };

    private static string GetGeometryType(JsonObject feature)
        => feature["geometry"] is JsonObject geometry ? geometry["type"]?.ToString() ?? string.Empty : string.Empty;

    private static bool IsPointFeature(JsonObject feature)
        => string.Equals(GetGeometryType(feature), "Point", StringComparison.OrdinalIgnoreCase);

    private static bool IsLineFeature(JsonObject feature)
        => string.Equals(GetGeometryType(feature), "LineString", StringComparison.OrdinalIgnoreCase);

    private static string? GetFeatureId(JsonObject feature) => feature["id"]?.ToString();

    private static string? GetString(JsonObject? obj, string key) => obj?[key]?.ToString();

    private static string Normalize(string? value)
        => string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToUpperInvariant().Replace(" ", "-");

    private static string CreateNodeSlug(string? name)
    {
        var normalized = Normalize(name);
        return string.IsNullOrWhiteSpace(normalized) ? $"NODE-{Guid.NewGuid():N}" : normalized;
    }

    private static string CreateEdgeId(string? from, string? to)
        => $"EDGE-{Normalize(from)}-{Normalize(to)}";

    private static bool EdgeMatches(MapEdge edge, string from, string to)
        => (Normalize(edge.From) == Normalize(from) && Normalize(edge.To) == Normalize(to))
           || (Normalize(edge.From) == Normalize(to) && Normalize(edge.To) == Normalize(from));
}
