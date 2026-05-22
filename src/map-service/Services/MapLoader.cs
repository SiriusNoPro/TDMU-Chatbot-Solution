using System.Globalization;
using System.Text;
using System.Text.Json;
using map_service.Models;
using Microsoft.Extensions.Logging;

namespace map_service.Services;

public static class MapLoader
{
    private const double VirtualNodeAttachRadiusMeters = 3d;

    public static MapGraph LoadGraph(string dataRoot)
    {
        if (string.IsNullOrWhiteSpace(dataRoot))
        {
            throw new ArgumentException("Data root path is invalid.", nameof(dataRoot));
        }

        var geoJsonPath = Path.Combine(dataRoot, "output_split.geojson");
        if (!File.Exists(geoJsonPath))
        {
            throw new FileNotFoundException("output_split.geojson not found", geoJsonPath);
        }

        return LoadGraphFromGeoJson(File.ReadAllText(geoJsonPath), null, $"file:{geoJsonPath}");
    }

    public static MapGraph LoadGraphFromGeoJson(string geoJson, ILogger? logger = null, string sourceName = "unknown")
    {
        var graph = new MapGraph
        {
            SourceName = sourceName,
            LastReloadedUtc = DateTime.UtcNow
        };

        if (string.IsNullOrWhiteSpace(geoJson))
        {
            logger?.LogWarning("GeoJSON payload is empty. Graph will be empty.");
            return graph;
        }

        using var document = JsonDocument.Parse(geoJson);
        if (!document.RootElement.TryGetProperty("features", out var features) || features.ValueKind != JsonValueKind.Array)
        {
            logger?.LogWarning("GeoJSON payload does not contain a valid features array.");
            return graph;
        }

        graph.FeatureCount = features.GetArrayLength();

        var pointFeatures = new List<PointFeatureDraft>();
        var featureIndex = -1;
        foreach (var feature in features.EnumerateArray())
        {
            featureIndex += 1;
            if (!IsGeometryType(feature, "Point"))
            {
                continue;
            }

            if (!TryReadCoordinatePair(feature, out var lat, out var lng))
            {
                continue;
            }

            var properties = TryGetProperties(feature);
            var displayName = ResolveDisplayName(feature, properties, featureIndex);
            var type = ResolveNodeType(properties, displayName);
            var description = ReadString(properties, "description", "chuc_nang");
            var restricted = ReadBool(properties, "restricted")
                || string.Equals(ReadString(properties, "access", "zone"), "restricted", StringComparison.OrdinalIgnoreCase);
            var roles = ExtractRoles(properties, restricted);

            pointFeatures.Add(new PointFeatureDraft(
                FeatureIndex: featureIndex,
                SourceFeatureId: ReadFeatureId(feature),
                Lat: lat,
                Lng: lng,
                Name: displayName,
                Type: type,
                Description: description,
                Restricted: restricted,
                Roles: roles,
                Aliases: CollectPointAliases(feature, properties, featureIndex, displayName)));
        }

        var dedupeKeyToNodeId = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var point in pointFeatures)
        {
            var dedupeKey = BuildDedupeKey(point.Name, point.Lat, point.Lng);
            if (!dedupeKeyToNodeId.TryGetValue(dedupeKey, out var nodeId))
            {
                nodeId = CreateCanonicalPointId(point.FeatureIndex);
                dedupeKeyToNodeId[dedupeKey] = nodeId;
                graph.Nodes[nodeId] = new MapNode
                {
                    Id = nodeId,
                    Name = point.Name,
                    Type = point.Type,
                    Lat = point.Lat,
                    Lng = point.Lng,
                    Weight = 1d,
                    Description = point.Description,
                    Restricted = point.Restricted,
                    Roles = point.Roles,
                    FeatureIndex = point.FeatureIndex,
                    SourceFeatureId = point.SourceFeatureId
                };
            }
            else
            {
                MergeNodeMetadata(graph.Nodes[nodeId], point);
            }

            var node = graph.Nodes[nodeId];
            node.Aliases.Add(node.Id);
            graph.AddAlias(node.Id, node.Id);

            foreach (var alias in point.Aliases)
            {
                if (string.IsNullOrWhiteSpace(alias))
                {
                    continue;
                }

                node.Aliases.Add(alias.Trim());
                graph.AddAlias(alias, node.Id);
            }
        }

        var lineIndex = -1;
        foreach (var feature in features.EnumerateArray())
        {
            lineIndex += 1;
            if (!IsGeometryType(feature, "LineString"))
            {
                continue;
            }

            if (!TryReadLineCoordinates(feature, out var points) || points.Count < 2)
            {
                continue;
            }

            var properties = TryGetProperties(feature);
            var from = ResolveEndpointNodeId(graph, properties, "from", points[0], logger);
            var to = ResolveEndpointNodeId(graph, properties, "to", points[^1], logger);

            if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
            {
                logger?.LogWarning("Skipped line feature at index {LineIndex} because one endpoint could not be resolved.", lineIndex);
                continue;
            }

            if (from.Equals(to, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var edgeId = ReadString(properties, "edge_id")
                ?? ReadFeatureId(feature)
                ?? $"EDGE_{lineIndex:D5}_{SanitizeIdSegment(from)}_{SanitizeIdSegment(to)}";
            var name = ReadString(properties, "name")
                ?? $"{graph.Nodes[from].Name} -> {graph.Nodes[to].Name}";
            var type = ReadString(properties, "edge_type", "type", "geometry_type") ?? "WALKWAY";
            var restricted = ReadBool(properties, "restricted")
                || string.Equals(ReadString(properties, "access", "zone"), "restricted", StringComparison.OrdinalIgnoreCase)
                || graph.Nodes[from].Restricted
                || graph.Nodes[to].Restricted;
            var restrictionReason = ReadString(properties, "restriction_reason", "blocked_reason", "closure_reason", "reason");
            var roles = ExtractRoles(properties, restricted, graph.Nodes[from].Roles, graph.Nodes[to].Roles);
            var bidirectional = ReadNullableBool(properties, "bidirectional") ?? true;
            var cost = ReadDouble(properties, "weight");
            if (cost is null || !double.IsFinite(cost.Value) || cost.Value <= 0)
            {
                cost = CalculateGeometryCost(points);
            }

            var edge = new MapEdge(
                edgeId,
                from,
                to,
                cost.Value,
                name,
                type,
                points,
                restricted,
                restrictionReason,
                roles,
                bidirectional);

            graph.Edges.Add(edge);
            graph.AddDirectedEdge(edge);

            if (bidirectional)
            {
                var reverseGeometry = points
                    .AsEnumerable()
                    .Reverse()
                    .Select(point => new[] { point[0], point[1] })
                    .ToList();
                graph.AddDirectedEdge(edge with
                {
                    From = to,
                    To = from,
                    Geometry = reverseGeometry
                });
            }
        }

        logger?.LogInformation(
            "Graph loaded from {SourceName}: {NodeCount} nodes, {EdgeCount} edges, {AliasCount} aliases.",
            graph.SourceName,
            graph.Nodes.Count,
            graph.Edges.Count,
            graph.Aliases.Count);

        return graph;
    }

    private static JsonElement TryGetProperties(JsonElement feature)
        => feature.TryGetProperty("properties", out var properties) && properties.ValueKind == JsonValueKind.Object
            ? properties
            : default;

    private static bool IsGeometryType(JsonElement feature, string geometryType)
    {
        if (!feature.TryGetProperty("geometry", out var geometry) || geometry.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        return geometry.TryGetProperty("type", out var typeProperty)
            && string.Equals(typeProperty.GetString(), geometryType, StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryReadCoordinatePair(JsonElement feature, out double lat, out double lng)
    {
        lat = default;
        lng = default;

        if (!feature.TryGetProperty("geometry", out var geometry)
            || !geometry.TryGetProperty("coordinates", out var coordinates)
            || coordinates.ValueKind != JsonValueKind.Array
            || coordinates.GetArrayLength() < 2)
        {
            return false;
        }

        lng = coordinates[0].GetDouble();
        lat = coordinates[1].GetDouble();
        return true;
    }

    private static bool TryReadLineCoordinates(JsonElement feature, out List<double[]> points)
    {
        points = new List<double[]>();

        if (!feature.TryGetProperty("geometry", out var geometry)
            || !geometry.TryGetProperty("coordinates", out var coordinates)
            || coordinates.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        foreach (var coordinate in coordinates.EnumerateArray())
        {
            if (coordinate.ValueKind != JsonValueKind.Array || coordinate.GetArrayLength() < 2)
            {
                continue;
            }

            points.Add(new[]
            {
                coordinate[1].GetDouble(),
                coordinate[0].GetDouble()
            });
        }

        return points.Count > 0;
    }

    private static string ResolveDisplayName(JsonElement feature, JsonElement properties, int featureIndex)
    {
        return ReadString(properties, "name", "name ", "parsed_from_name", "code", "node")
            ?? BuildRoomLabel(properties)
            ?? ReadFeatureId(feature)
            ?? CreateCanonicalPointId(featureIndex);
    }

    private static string ResolveNodeType(JsonElement properties, string displayName)
    {
        var explicitType = ReadString(properties, "type", "kind");
        if (!string.IsNullOrWhiteSpace(explicitType))
        {
            return explicitType.Trim().ToUpperInvariant();
        }

        if (!string.IsNullOrWhiteSpace(ReadString(properties, "room_code", "room_number", "parsed_from_name")))
        {
            return "ROOM";
        }

        if (displayName.Contains("hành lang", StringComparison.OrdinalIgnoreCase)
            || displayName.Contains("hanh lang", StringComparison.OrdinalIgnoreCase)
            || displayName.Contains("cầu thang", StringComparison.OrdinalIgnoreCase)
            || displayName.Contains("cau thang", StringComparison.OrdinalIgnoreCase))
        {
            return "ROUTE_POINT";
        }

        return "POI";
    }

    private static string? BuildRoomLabel(JsonElement properties)
    {
        var building = ReadString(properties, "building");
        var roomCode = ReadString(properties, "room_code");
        if (!string.IsNullOrWhiteSpace(building) && !string.IsNullOrWhiteSpace(roomCode))
        {
            return $"{building}.{roomCode}";
        }

        return null;
    }

    private static IReadOnlyList<string> CollectPointAliases(JsonElement feature, JsonElement properties, int featureIndex, string displayName)
    {
        var aliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            CreateCanonicalPointId(featureIndex),
            $"FEATURE_{featureIndex:D5}"
        };

        var sourceFeatureId = ReadFeatureId(feature);
        if (!string.IsNullOrWhiteSpace(sourceFeatureId))
        {
            aliases.Add(sourceFeatureId);
        }

        foreach (var key in new[]
                 {
                     "name", "name ", "parsed_from_name", "node", "code", "room_number", "room_code"
                 })
        {
            var value = ReadString(properties, key);
            if (!string.IsNullOrWhiteSpace(value))
            {
                aliases.Add(value.Trim());
            }
        }

        var roomLabel = BuildRoomLabel(properties);
        if (!string.IsNullOrWhiteSpace(roomLabel))
        {
            aliases.Add(roomLabel);
        }

        if (!string.IsNullOrWhiteSpace(displayName))
        {
            aliases.Add(displayName.Trim());
        }

        return aliases.ToList();
    }

    private static string ResolveEndpointNodeId(MapGraph graph, JsonElement properties, string endpointPrefix, double[] endpointCoordinate, ILogger? logger)
    {
        var candidates = new List<string?>
        {
            ReadString(properties, endpointPrefix),
            ReadString(properties, $"{endpointPrefix}_feature_id"),
            BuildPointAliasFromFeatureIndex(ReadInt(properties, $"{endpointPrefix}_feature_index")),
            BuildFeatureAliasFromFeatureIndex(ReadInt(properties, $"{endpointPrefix}_feature_index")),
            ReadString(properties, $"{endpointPrefix}_name")
        };

        foreach (var candidate in candidates)
        {
            var nodeId = graph.ResolveNodeId(candidate);
            if (!string.IsNullOrWhiteSpace(nodeId))
            {
                return nodeId;
            }
        }

        var endpointName = ReadString(properties, $"{endpointPrefix}_name")
            ?? ReadString(properties, endpointPrefix)
            ?? $"VIRTUAL_{endpointPrefix.ToUpperInvariant()}_{graph.Nodes.Count + 1:D5}";

        var nearestNodeId = FindNearestNodeId(graph, endpointCoordinate, VirtualNodeAttachRadiusMeters);
        if (!string.IsNullOrWhiteSpace(nearestNodeId))
        {
            graph.AddAlias(endpointName, nearestNodeId);
            return nearestNodeId;
        }

        var virtualNodeId = CreateVirtualNodeId(endpointName, graph.Nodes.Count + 1);
        if (!graph.Nodes.ContainsKey(virtualNodeId))
        {
            var virtualNode = new MapNode
            {
                Id = virtualNodeId,
                Name = endpointName,
                Type = "ROUTE_POINT",
                Lat = endpointCoordinate[0],
                Lng = endpointCoordinate[1],
                Weight = 1d,
                Restricted = false,
                Roles = Array.Empty<string>()
            };
            virtualNode.Aliases.Add(virtualNodeId);
            virtualNode.Aliases.Add(endpointName);
            graph.Nodes[virtualNodeId] = virtualNode;
            graph.AddAlias(virtualNodeId, virtualNodeId);
            graph.AddAlias(endpointName, virtualNodeId);
            logger?.LogWarning("Created virtual route node {VirtualNodeId} for unresolved endpoint {EndpointName}.", virtualNodeId, endpointName);
        }

        return virtualNodeId;
    }

    private static void MergeNodeMetadata(MapNode node, PointFeatureDraft point)
    {
        if (string.IsNullOrWhiteSpace(node.Description) && !string.IsNullOrWhiteSpace(point.Description))
        {
            node.Description = point.Description;
        }

        if (string.Equals(node.Type, "POI", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(point.Type, "POI", StringComparison.OrdinalIgnoreCase))
        {
            node.Type = point.Type;
        }

        node.Restricted = node.Restricted || point.Restricted;
        node.Roles = node.Roles
            .Concat(point.Roles)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string? FindNearestNodeId(MapGraph graph, double[] coordinate, double maxDistanceMeters)
    {
        string? nearestNodeId = null;
        var nearestDistance = double.MaxValue;

        foreach (var node in graph.Nodes.Values)
        {
            var distance = HaversineMeters(coordinate, new[] { node.Lat, node.Lng });
            if (distance >= nearestDistance || distance > maxDistanceMeters)
            {
                continue;
            }

            nearestDistance = distance;
            nearestNodeId = node.Id;
        }

        return nearestNodeId;
    }

    private static string CreateCanonicalPointId(int featureIndex) => $"POINT_{featureIndex:D5}";

    private static string? BuildPointAliasFromFeatureIndex(int? featureIndex)
        => featureIndex is null ? null : $"POINT_{featureIndex.Value:D5}";

    private static string? BuildFeatureAliasFromFeatureIndex(int? featureIndex)
        => featureIndex is null ? null : $"FEATURE_{featureIndex.Value:D5}";

    private static string CreateVirtualNodeId(string endpointName, int sequence)
    {
        var baseName = SanitizeIdSegment(endpointName);
        return string.IsNullOrWhiteSpace(baseName) ? $"VIRTUAL_{sequence:D5}" : $"VIRTUAL_{baseName}_{sequence:D5}";
    }

    private static string BuildDedupeKey(string name, double lat, double lng)
        => $"{name.Trim().ToUpperInvariant()}|{Math.Round(lat, 8).ToString(CultureInfo.InvariantCulture)}|{Math.Round(lng, 8).ToString(CultureInfo.InvariantCulture)}";

    private static string SanitizeIdSegment(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var character in value.Trim().ToUpperInvariant())
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
            }
            else if (builder.Length == 0 || builder[^1] != '_')
            {
                builder.Append('_');
            }
        }

        return builder.ToString().Trim('_');
    }

    private static string? ReadFeatureId(JsonElement feature)
    {
        if (!feature.TryGetProperty("id", out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString()?.Trim(),
            JsonValueKind.Number => value.ToString(),
            JsonValueKind.True => bool.TrueString,
            JsonValueKind.False => bool.FalseString,
            _ => value.ToString()
        };
    }

    private static string? ReadString(JsonElement properties, params string[] keys)
    {
        if (properties.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var key in keys)
        {
            if (!properties.TryGetProperty(key, out var value))
            {
                continue;
            }

            switch (value.ValueKind)
            {
                case JsonValueKind.String:
                {
                    var text = value.GetString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        return text;
                    }

                    break;
                }
                case JsonValueKind.Number:
                case JsonValueKind.True:
                case JsonValueKind.False:
                    return value.ToString();
            }
        }

        return null;
    }

    private static double? ReadDouble(JsonElement properties, params string[] keys)
    {
        var text = ReadString(properties, keys);
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
    }

    private static int? ReadInt(JsonElement properties, params string[] keys)
    {
        var text = ReadString(properties, keys);
        return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
    }

    private static bool ReadBool(JsonElement properties, params string[] keys)
        => ReadNullableBool(properties, keys) ?? false;

    private static bool? ReadNullableBool(JsonElement properties, params string[] keys)
    {
        var text = ReadString(properties, keys);
        return bool.TryParse(text, out var value) ? value : null;
    }

    private static IReadOnlyList<string> ExtractRoles(JsonElement properties, bool restricted, params IReadOnlyList<string>[] inheritedRoles)
    {
        var roles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rawRoles = ReadString(properties, "roles", "allowed_roles", "access");
        if (!string.IsNullOrWhiteSpace(rawRoles))
        {
            foreach (var role in rawRoles.Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                roles.Add(role);
            }
        }

        foreach (var inheritedRoleSet in inheritedRoles)
        {
            foreach (var role in inheritedRoleSet ?? Array.Empty<string>())
            {
                roles.Add(role);
            }
        }

        if (restricted && roles.Count == 0)
        {
            roles.Add("Restricted");
        }

        return roles.ToList();
    }

    private static double CalculateGeometryCost(IReadOnlyList<double[]> points)
    {
        var total = 0d;
        for (var index = 1; index < points.Count; index += 1)
        {
            total += HaversineMeters(points[index - 1], points[index]);
        }

        return total;
    }

    public static double HaversineMeters(double[] a, double[] b)
    {
        static double ToRadians(double value) => value * Math.PI / 180d;

        const double earthRadius = 6371000d;
        var dLat = ToRadians(b[0] - a[0]);
        var dLng = ToRadians(b[1] - a[1]);
        var lat1 = ToRadians(a[0]);
        var lat2 = ToRadians(b[0]);
        var sinLat = Math.Sin(dLat / 2d);
        var sinLng = Math.Sin(dLng / 2d);
        var haversine = sinLat * sinLat + Math.Cos(lat1) * Math.Cos(lat2) * sinLng * sinLng;
        return 2d * earthRadius * Math.Asin(Math.Sqrt(haversine));
    }

    private sealed record PointFeatureDraft(
        int FeatureIndex,
        string? SourceFeatureId,
        double Lat,
        double Lng,
        string Name,
        string Type,
        string? Description,
        bool Restricted,
        IReadOnlyList<string> Roles,
        IReadOnlyList<string> Aliases);
}
