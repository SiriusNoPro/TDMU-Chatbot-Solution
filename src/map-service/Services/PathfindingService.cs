using map_service.Models;

namespace map_service.Services;

public sealed class PathfindingService
{
    private const string DefaultAlgorithm = "astar";

    private readonly MapGraph _graph;

    public PathfindingService(MapGraph graph)
    {
        _graph = graph;
    }

    public bool HasNode(string? nodeIdOrAlias) => _graph.HasNode(nodeIdOrAlias);

    public IReadOnlyList<RouteNodeDto> GetRouteNodes()
        => _graph.Nodes.Values
            .OrderBy(node => node.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(node => node.Id, StringComparer.OrdinalIgnoreCase)
            .Select(node => new RouteNodeDto(
                node.Id,
                node.Name,
                node.Type,
                node.Lat,
                node.Lng,
                node.Weight,
                node.Restricted,
                node.Roles))
            .ToList();

    public RouteResult FindShortestRoute(string start, string end, string? algorithm = null, bool allowRestricted = false)
    {
        var selectedAlgorithm = string.IsNullOrWhiteSpace(algorithm)
            ? DefaultAlgorithm
            : algorithm.Trim().ToLowerInvariant();
        if (selectedAlgorithm is not ("astar" or "dijkstra"))
        {
            selectedAlgorithm = DefaultAlgorithm;
        }

        var startNode = _graph.GetNode(start);
        var endNode = _graph.GetNode(end);
        if (startNode is null || endNode is null)
        {
            return new RouteResult(
                Start: start,
                End: end,
                Path: new List<string>(),
                PathNodeIds: new List<string>(),
                Geometry: new List<double[]>(),
                TotalCost: 0,
                Algorithm: selectedAlgorithm,
                Reachable: false,
                RestrictedSegments: 0,
                Warnings: new List<string> { "Không tìm thấy điểm bắt đầu hoặc điểm kết thúc trong đồ thị route." });
        }

        if (!allowRestricted && startNode.Restricted)
        {
            return BuildBlockedResult(start, end, selectedAlgorithm, $"Diem bat dau {startNode.Name} nam trong khu han che.");
        }

        if (!allowRestricted && endNode.Restricted)
        {
            return BuildBlockedResult(start, end, selectedAlgorithm, $"Diem ket thuc {endNode.Name} nam trong khu han che.");
        }

        if (startNode.Id.Equals(endNode.Id, StringComparison.OrdinalIgnoreCase))
        {
            return new RouteResult(
                Start: startNode.Name,
                End: endNode.Name,
                Path: new List<string> { startNode.Name },
                PathNodeIds: new List<string> { startNode.Id },
                Geometry: new List<double[]> { new[] { startNode.Lat, startNode.Lng } },
                TotalCost: 0,
                Algorithm: selectedAlgorithm,
                Reachable: true,
                RestrictedSegments: 0,
                Warnings: Array.Empty<string>());
        }

        var distances = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
        {
            [startNode.Id] = 0d
        };
        var previousNode = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var previousEdge = new Dictionary<string, MapEdge>(StringComparer.OrdinalIgnoreCase);
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var queue = new PriorityQueue<string, double>();
        var restrictedEdges = allowRestricted
            ? Array.Empty<MapEdge>()
            : _graph.Edges.Where(edge => edge.Restricted).ToArray();
        queue.Enqueue(startNode.Id, 0d);

        while (queue.TryDequeue(out var currentNodeId, out _))
        {
            if (!visited.Add(currentNodeId))
            {
                continue;
            }

            if (currentNodeId.Equals(endNode.Id, StringComparison.OrdinalIgnoreCase))
            {
                var pathNodeIds = BuildPathNodeIds(previousNode, endNode.Id);
                var geometry = BuildGeometry(pathNodeIds, previousEdge);
                var restrictedSegments = CountRestrictedSegments(pathNodeIds, previousEdge);
                var warnings = restrictedSegments > 0
                    ? new List<string> { "Lo trinh co di qua khu han che." }
                    : new List<string>();
                var path = pathNodeIds.Select(nodeId => _graph.Nodes[nodeId].Name).ToList();
                return new RouteResult(
                    Start: startNode.Name,
                    End: endNode.Name,
                    Path: path,
                    PathNodeIds: pathNodeIds,
                    Geometry: geometry,
                    TotalCost: distances[endNode.Id],
                    Algorithm: selectedAlgorithm,
                    Reachable: true,
                    RestrictedSegments: restrictedSegments,
                    Warnings: warnings);
            }

            if (!_graph.Adjacency.TryGetValue(currentNodeId, out var edges))
            {
                continue;
            }

            foreach (var edge in edges)
            {
                if (visited.Contains(edge.To))
                {
                    continue;
                }

                if (edge.Restricted && !allowRestricted)
                {
                    continue;
                }

                if (!allowRestricted && CrossesRestrictedEdge(edge, restrictedEdges))
                {
                    continue;
                }

                var nextDistance = distances[currentNodeId] + edge.Cost;
                if (distances.TryGetValue(edge.To, out var knownDistance) && nextDistance >= knownDistance)
                {
                    continue;
                }

                distances[edge.To] = nextDistance;
                previousNode[edge.To] = currentNodeId;
                previousEdge[edge.To] = edge;

                var priority = selectedAlgorithm == "astar"
                    ? nextDistance + EstimateDistanceToGoal(edge.To, endNode.Id)
                    : nextDistance;
                queue.Enqueue(edge.To, priority);
            }
        }

        return new RouteResult(
            Start: startNode.Name,
            End: endNode.Name,
            Path: new List<string>(),
            PathNodeIds: new List<string>(),
            Geometry: new List<double[]>(),
            TotalCost: 0,
            Algorithm: selectedAlgorithm,
            Reachable: false,
            RestrictedSegments: 0,
            Warnings: new List<string> { "Không tìm thấy lộ trình hợp lệ giữa 2 điểm với cấu hình hiện tại." });
    }

    private RouteResult BuildBlockedResult(string requestedStart, string requestedEnd, string algorithm, string warning)
        => new(
            Start: requestedStart,
            End: requestedEnd,
            Path: new List<string>(),
            PathNodeIds: new List<string>(),
            Geometry: new List<double[]>(),
            TotalCost: 0,
            Algorithm: algorithm,
            Reachable: false,
            RestrictedSegments: 0,
            Warnings: new List<string> { warning });

    private double EstimateDistanceToGoal(string fromNodeId, string toNodeId)
    {
        var from = _graph.Nodes[fromNodeId];
        var to = _graph.Nodes[toNodeId];
        return MapLoader.HaversineMeters(new[] { from.Lat, from.Lng }, new[] { to.Lat, to.Lng });
    }

    private static bool CrossesRestrictedEdge(MapEdge candidate, IReadOnlyList<MapEdge> restrictedEdges)
    {
        if (candidate.Geometry.Count < 2 || restrictedEdges.Count == 0)
        {
            return false;
        }

        foreach (var restrictedEdge in restrictedEdges)
        {
            if (restrictedEdge.Geometry.Count < 2)
            {
                continue;
            }

            for (var candidateIndex = 1; candidateIndex < candidate.Geometry.Count; candidateIndex += 1)
            {
                var candidateStart = candidate.Geometry[candidateIndex - 1];
                var candidateEnd = candidate.Geometry[candidateIndex];

                for (var restrictedIndex = 1; restrictedIndex < restrictedEdge.Geometry.Count; restrictedIndex += 1)
                {
                    var restrictedStart = restrictedEdge.Geometry[restrictedIndex - 1];
                    var restrictedEnd = restrictedEdge.Geometry[restrictedIndex];
                    if (SegmentsIntersectBeyondSharedEndpoint(candidateStart, candidateEnd, restrictedStart, restrictedEnd))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static bool SegmentsIntersectBeyondSharedEndpoint(double[] a, double[] b, double[] c, double[] d)
    {
        var o1 = Orientation(a, b, c);
        var o2 = Orientation(a, b, d);
        var o3 = Orientation(c, d, a);
        var o4 = Orientation(c, d, b);

        var intersects = (o1 != o2 && o3 != o4)
            || (o1 == 0 && IsPointOnSegment(a, c, b))
            || (o2 == 0 && IsPointOnSegment(a, d, b))
            || (o3 == 0 && IsPointOnSegment(c, a, d))
            || (o4 == 0 && IsPointOnSegment(c, b, d));

        return intersects && !IsSharedEndpointOnly(a, b, c, d);
    }

    private static int Orientation(double[] a, double[] b, double[] c)
    {
        var value = ((b[1] - a[1]) * (c[0] - b[0])) - ((b[0] - a[0]) * (c[1] - b[1]));
        if (Math.Abs(value) < 1e-12)
        {
            return 0;
        }

        return value > 0 ? 1 : 2;
    }

    private static bool IsPointOnSegment(double[] a, double[] b, double[] c)
        => RoundCoordinate(b[1]) <= Math.Max(RoundCoordinate(a[1]), RoundCoordinate(c[1]))
           && RoundCoordinate(b[1]) >= Math.Min(RoundCoordinate(a[1]), RoundCoordinate(c[1]))
           && RoundCoordinate(b[0]) <= Math.Max(RoundCoordinate(a[0]), RoundCoordinate(c[0]))
           && RoundCoordinate(b[0]) >= Math.Min(RoundCoordinate(a[0]), RoundCoordinate(c[0]));

    private static bool IsSharedEndpointOnly(double[] a, double[] b, double[] c, double[] d)
    {
        var sharedEndpointCount = new[] { a, b }
            .Count(candidatePoint => PointsEqual(candidatePoint, c) || PointsEqual(candidatePoint, d));

        if (sharedEndpointCount != 1)
        {
            return false;
        }

        return !IsInteriorPointOnSegment(a, c, b)
            && !IsInteriorPointOnSegment(a, d, b)
            && !IsInteriorPointOnSegment(c, a, d)
            && !IsInteriorPointOnSegment(c, b, d);
    }

    private static bool IsInteriorPointOnSegment(double[] a, double[] b, double[] c)
        => IsPointOnSegment(a, b, c) && !PointsEqual(a, b) && !PointsEqual(c, b);

    private static bool PointsEqual(double[] left, double[] right)
        => Math.Abs(left[0] - right[0]) < 1e-9 && Math.Abs(left[1] - right[1]) < 1e-9;

    private static double RoundCoordinate(double value) => Math.Round(value, 9);

    private static List<string> BuildPathNodeIds(IReadOnlyDictionary<string, string?> previousNode, string endNodeId)
    {
        var path = new List<string>();
        string? current = endNodeId;
        while (!string.IsNullOrWhiteSpace(current))
        {
            path.Add(current);
            previousNode.TryGetValue(current, out current);
        }

        path.Reverse();
        return path;
    }

    private static List<double[]> BuildGeometry(IReadOnlyList<string> pathNodeIds, IReadOnlyDictionary<string, MapEdge> previousEdge)
    {
        var geometry = new List<double[]>();
        for (var index = 1; index < pathNodeIds.Count; index += 1)
        {
            if (!previousEdge.TryGetValue(pathNodeIds[index], out var edge))
            {
                continue;
            }

            foreach (var point in edge.Geometry)
            {
                if (geometry.Count > 0)
                {
                    var last = geometry[^1];
                    if (Math.Abs(last[0] - point[0]) < 1e-9 && Math.Abs(last[1] - point[1]) < 1e-9)
                    {
                        continue;
                    }
                }

                geometry.Add(new[] { point[0], point[1] });
            }
        }

        return geometry;
    }

    private static int CountRestrictedSegments(IReadOnlyList<string> pathNodeIds, IReadOnlyDictionary<string, MapEdge> previousEdge)
    {
        var count = 0;
        for (var index = 1; index < pathNodeIds.Count; index += 1)
        {
            if (previousEdge.TryGetValue(pathNodeIds[index], out var edge) && edge.Restricted)
            {
                count += 1;
            }
        }

        return count;
    }

    public sealed record RouteNodeDto(string Id, string Name, string Type, double Lat, double Lng, double Weight, bool Restricted, IReadOnlyList<string> Roles);

    public sealed record RouteResult(
        string Start,
        string End,
        List<string> Path,
        List<string> PathNodeIds,
        List<double[]> Geometry,
        double TotalCost,
        string Algorithm,
        bool Reachable,
        int RestrictedSegments,
        IReadOnlyList<string> Warnings);
}
