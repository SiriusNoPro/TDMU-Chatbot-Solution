using map_service.Models;
using map_service.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace map_service.Controllers;

[ApiController]
[Route("api/map")]
public sealed class MapController : ControllerBase
{
    private readonly MapGraph _graph;
    private readonly PathfindingService _router;
    private readonly CampusMapStorage _storage;
    private readonly RouteGeoJsonSource _routeSource;
    private readonly MapAdminService _adminService;

    public MapController(
        MapGraph graph,
        PathfindingService router,
        CampusMapStorage storage,
        RouteGeoJsonSource routeSource,
        MapAdminService adminService)
    {
        _graph = graph;
        _router = router;
        _storage = storage;
        _routeSource = routeSource;
        _adminService = adminService;
    }

    [AllowAnonymous]
    [HttpGet("health")]
    public IActionResult Health()
        => Ok(new
        {
            service = "map-service",
            source = _graph.SourceName,
            nodes = _graph.Nodes.Count,
            edges = _graph.Edges.Count,
            aliases = _graph.Aliases.Count,
            features = _graph.FeatureCount,
            reloadedAtUtc = _graph.LastReloadedUtc,
            readOnly = _storage.IsReadOnly
        });

    [AllowAnonymous]
    [HttpGet("route")]
    public IActionResult GetRoute([FromQuery] string start, [FromQuery] string end, [FromQuery] string? algorithm, [FromQuery] bool allowRestricted = false)
    {
        var startExists = _router.HasNode(start);
        var endExists = _router.HasNode(end);
        if (!startExists || !endExists)
        {
            return NotFound(new
            {
                error = "node not found",
                startExists,
                endExists,
                resolvedStart = _graph.ResolveNodeId(start),
                resolvedEnd = _graph.ResolveNodeId(end)
            });
        }

        var route = _router.FindShortestRoute(start, end, algorithm, allowRestricted);
        return Ok(route);
    }

    [AllowAnonymous]
    [HttpGet("nodes")]
    public async Task<IActionResult> GetNodes([FromQuery] string? type, CancellationToken cancellationToken)
        => Ok(await _adminService.GetNodesAsync(type));

    [AllowAnonymous]
    [HttpGet("edges")]
    public async Task<IActionResult> GetEdges(CancellationToken cancellationToken)
        => Ok(await _adminService.GetEdgesAsync());

    [AllowAnonymous]
    [HttpGet("campus")]
    public IActionResult GetCampus()
        => Content(_routeSource.Read(), "application/json");

    [AllowAnonymous]
    [HttpGet("dataset")]
    public async Task<IActionResult> GetDataset(CancellationToken cancellationToken)
        => Ok(await _adminService.GetDatasetAsync());

    [Authorize(Policy = "MapAdmin")]
    [HttpPut("campus")]
    public async Task<IActionResult> UpdateCampus()
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync();
        if (string.IsNullOrWhiteSpace(body))
        {
            return BadRequest(new { error = "empty body" });
        }

        _storage.Write(body);
        var refreshed = MapLoader.LoadGraphFromGeoJson(body, null, "mongo");
        _graph.Replace(refreshed);
        return Ok(new { status = "saved", nodes = _graph.Nodes.Count, edges = _graph.Edges.Count });
    }

    [Authorize(Policy = "MapAdmin")]
    [HttpGet("admin/nodes")]
    public async Task<IActionResult> GetAdminNodes([FromQuery] string? type, CancellationToken cancellationToken)
        => Ok(await _adminService.GetNodesAsync(type));

    [Authorize(Policy = "MapAdmin")]
    [HttpPost("admin/nodes")]
    public async Task<IActionResult> CreateNode([FromBody] UpsertNodeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var saved = await _adminService.SaveNodeAsync(request);
            return StatusCode(StatusCodes.Status201Created, saved);
        }
        catch (Exception exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }

    [Authorize(Policy = "MapAdmin")]
    [HttpPut("admin/nodes/{id}")]
    public async Task<IActionResult> UpdateNode(string id, [FromBody] UpsertNodeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var saved = await _adminService.SaveNodeAsync(request with { Id = id });
            return Ok(saved);
        }
        catch (Exception exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }

    [Authorize(Policy = "MapAdmin")]
    [HttpDelete("admin/nodes/{id}")]
    public async Task<IActionResult> DeleteNode(string id, CancellationToken cancellationToken)
        => await _adminService.DeleteNodeAsync(id) ? NoContent() : NotFound();

    [Authorize(Policy = "MapAdmin")]
    [HttpGet("admin/edges")]
    public async Task<IActionResult> GetAdminEdges(CancellationToken cancellationToken)
        => Ok(await _adminService.GetEdgesAsync());

    public sealed class AdminEdgeRequest
    {
        public string? Id { get; set; }
        public string FromNodeId { get; set; } = string.Empty;
        public string ToNodeId { get; set; } = string.Empty;
        public double Weight { get; set; }
        public double? DistanceMeters { get; set; }
        public string? Name { get; set; }
        public string? Type { get; set; }
        public bool Restricted { get; set; }
        public string? RestrictionReason { get; set; }
    }

    [Authorize(Policy = "MapAdmin")]
    [HttpPost("admin/edges")]
    public async Task<IActionResult> CreateEdge([FromBody] AdminEdgeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var saved = await _adminService.SaveEdgeAsync(
                request.Id,
                new UpsertEdgeRequest(request.FromNodeId, request.ToNodeId, request.Weight <= 0 ? request.DistanceMeters ?? 1 : request.Weight, request.Type, request.Restricted, request.RestrictionReason),
                request.Name);
            return StatusCode(StatusCodes.Status201Created, saved);
        }
        catch (Exception exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }

    [Authorize(Policy = "MapAdmin")]
    [HttpPut("admin/edges/{id}")]
    public async Task<IActionResult> UpdateEdge(string id, [FromBody] AdminEdgeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var saved = await _adminService.SaveEdgeAsync(
                id,
                new UpsertEdgeRequest(request.FromNodeId, request.ToNodeId, request.Weight <= 0 ? request.DistanceMeters ?? 1 : request.Weight, request.Type, request.Restricted, request.RestrictionReason),
                request.Name);
            return Ok(saved);
        }
        catch (Exception exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }

    [Authorize(Policy = "MapAdmin")]
    [HttpDelete("admin/edges/{id}")]
    public async Task<IActionResult> DeleteEdge(string id, CancellationToken cancellationToken)
        => await _adminService.DeleteEdgeAsync(id) ? NoContent() : NotFound();

    [Authorize(Policy = "MapAdmin")]
    [HttpGet("admin/poi-rooms")]
    public async Task<IActionResult> GetPoiRooms(CancellationToken cancellationToken)
        => Ok(await _adminService.GetPoiRoomsAsync());
}
