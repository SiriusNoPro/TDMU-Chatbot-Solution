namespace map_service.Models;

public sealed class MapNode
{
    public required string Id { get; init; }
    public required string Name { get; set; }
    public required string Type { get; set; }
    public double Lat { get; set; }
    public double Lng { get; set; }
    public double Weight { get; set; } = 1d;
    public string? Description { get; set; }
    public bool Restricted { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
    public int? FeatureIndex { get; set; }
    public string? SourceFeatureId { get; set; }
    public HashSet<string> Aliases { get; } = new(StringComparer.OrdinalIgnoreCase);
}
