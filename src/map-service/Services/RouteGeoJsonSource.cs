namespace map_service.Services;

public sealed class RouteGeoJsonSource
{
    private readonly CampusMapStorage _campusMapStorage;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<RouteGeoJsonSource> _logger;

    public RouteGeoJsonSource(
        CampusMapStorage campusMapStorage,
        IWebHostEnvironment environment,
        ILogger<RouteGeoJsonSource> logger)
    {
        _campusMapStorage = campusMapStorage;
        _environment = environment;
        _logger = logger;
    }

    public GeoJsonSourceResult ReadWithMetadata()
    {
        if (_campusMapStorage.HasFeatureData())
        {
            _logger.LogInformation("Loading effective route source from Mongo collection.");
            return new GeoJsonSourceResult(_campusMapStorage.Read(), "mongo");
        }

        var filePath = ResolveRouteFilePath();
        if (!string.IsNullOrWhiteSpace(filePath) && File.Exists(filePath))
        {
            _logger.LogInformation("Mongo campus data is empty. Falling back to route file {RouteFilePath}.", filePath);
            return new GeoJsonSourceResult(File.ReadAllText(filePath), $"file:{filePath}");
        }

        _logger.LogWarning("No route GeoJSON was found in Mongo or on disk. Returning empty FeatureCollection.");
        return new GeoJsonSourceResult(_campusMapStorage.Read(), "mongo-empty");
    }

    public string Read() => ReadWithMetadata().Json;

    private string? ResolveRouteFilePath()
    {
        var contentRoot = _environment.ContentRootPath;
        var candidates = new[]
        {
            Path.GetFullPath(Path.Combine(contentRoot, "output_split.geojson")),
            Path.GetFullPath(Path.Combine(contentRoot, "..", "output_split.geojson")),
            Path.GetFullPath(Path.Combine(contentRoot, "..", "..", "output_split.geojson")),
            Path.GetFullPath(Path.Combine(contentRoot, "..", "..", "..", "output_split.geojson")),
            Path.GetFullPath(Path.Combine(contentRoot, "..", "..", "..", "..", "output_split.geojson")),
            Path.GetFullPath(Path.Combine(contentRoot, "Data", "output_split.geojson")),
            Path.GetFullPath(Path.Combine(contentRoot, "data", "output_split.geojson"))
        };

        return candidates.FirstOrDefault(File.Exists);
    }
}

public sealed record GeoJsonSourceResult(string Json, string SourceName);
