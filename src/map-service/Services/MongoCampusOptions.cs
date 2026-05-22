namespace map_service.Services;

public sealed record MongoCampusOptions(
    string ConnectionString,
    string DatabaseName,
    string FeaturesCollection,
    string FeatureCollectionType,
    string BootstrapNote)
{
    public static MongoCampusOptions FromConfig(IConfiguration configuration)
        => new(
            configuration["Mongo:ConnectionString"] ?? "mongodb://localhost:27017",
            configuration["Mongo:DatabaseName"] ?? "tdmu_map",
            configuration["Mongo:FeaturesCollection"] ?? "features",
            configuration["Mongo:FeatureCollectionType"] ?? "FeatureCollection",
            configuration["Mongo:BootstrapNote"] ?? "Bootstrap document created by map-service startup.");
}
