using map_service.Models;

namespace map_service.Services;

public sealed class MapGraph
{
    public Dictionary<string, MapNode> Nodes { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<MapEdge> Edges { get; } = new();
    public Dictionary<string, List<MapEdge>> Adjacency { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> Aliases { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> AmbiguousAliases { get; } = new(StringComparer.OrdinalIgnoreCase);

    public string SourceName { get; set; } = "unknown";
    public int FeatureCount { get; set; }
    public DateTime LastReloadedUtc { get; set; } = DateTime.UtcNow;

    public bool HasNode(string? idOrAlias) => ResolveNodeId(idOrAlias) is not null;

    public string? ResolveNodeId(string? idOrAlias)
    {
        if (string.IsNullOrWhiteSpace(idOrAlias))
        {
            return null;
        }

        var key = idOrAlias.Trim();
        if (Nodes.ContainsKey(key))
        {
            return key;
        }

        if (Aliases.TryGetValue(key, out var resolved))
        {
            return resolved;
        }

        return null;
    }

    public MapNode? GetNode(string? idOrAlias)
    {
        var nodeId = ResolveNodeId(idOrAlias);
        return nodeId is not null && Nodes.TryGetValue(nodeId, out var node) ? node : null;
    }

    public void AddAlias(string? alias, string nodeId)
    {
        if (string.IsNullOrWhiteSpace(alias) || string.IsNullOrWhiteSpace(nodeId))
        {
            return;
        }

        var normalized = alias.Trim();
        if (Nodes.ContainsKey(normalized) && !normalized.Equals(nodeId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (Aliases.TryGetValue(normalized, out var existingNodeId))
        {
            if (!existingNodeId.Equals(nodeId, StringComparison.OrdinalIgnoreCase))
            {
                AmbiguousAliases.Add(normalized);
            }

            return;
        }

        Aliases[normalized] = nodeId;
    }

    public void AddDirectedEdge(MapEdge edge)
    {
        if (!Adjacency.TryGetValue(edge.From, out var edges))
        {
            edges = new List<MapEdge>();
            Adjacency[edge.From] = edges;
        }

        edges.Add(edge);
    }

    public void Replace(MapGraph source)
    {
        Nodes.Clear();
        Edges.Clear();
        Adjacency.Clear();
        Aliases.Clear();
        AmbiguousAliases.Clear();

        foreach (var entry in source.Nodes)
        {
            Nodes[entry.Key] = entry.Value;
        }

        foreach (var edge in source.Edges)
        {
            Edges.Add(edge);
        }

        foreach (var entry in source.Adjacency)
        {
            Adjacency[entry.Key] = entry.Value.ToList();
        }

        foreach (var entry in source.Aliases)
        {
            Aliases[entry.Key] = entry.Value;
        }

        foreach (var alias in source.AmbiguousAliases)
        {
            AmbiguousAliases.Add(alias);
        }

        SourceName = source.SourceName;
        FeatureCount = source.FeatureCount;
        LastReloadedUtc = source.LastReloadedUtc;
    }
}
