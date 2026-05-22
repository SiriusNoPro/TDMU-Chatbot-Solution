namespace map_service.Models;

public record NodeDto(
    string Id,
    double Lat,
    double Lng,
    string Name,
    string Type,
    string? Description,
    bool IsRoutable,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record EdgeDto(
    string Id,
    string FromNodeId,
    string ToNodeId,
    double Weight,
    string? Type,
    string? Name,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record MapStatsDto(
    int NodeCount,
    int EdgeCount,
    int RoutableNodes,
    double AvgDegree,
    List<string> NodeTypes);

public record UpsertNodeRequest(
    string? Id = null,
    double Lat = 0,
    double Lng = 0,
    string Name = "",
    string Type = "",
    string? Description = null,
    bool IsRoutable = false);

public record UpsertEdgeRequest(
    string FromNodeId,
    string ToNodeId,
    double Weight,
    string? Type = null,
    bool Restricted = false,
    string? RestrictionReason = null);

public record NodeSearchResult(
    string Id,
    string Name,
    string Type,
    double Lat,
    double Lng,
    double Score);
