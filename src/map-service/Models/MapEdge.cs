namespace map_service.Models;

public sealed record MapEdge(
    string Id,
    string From,
    string To,
    double Cost,
    string Name,
    string Type,
    IReadOnlyList<double[]> Geometry,
    bool Restricted,
    string? RestrictionReason,
    IReadOnlyList<string> Roles,
    bool Bidirectional = true);
