using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Driver;

namespace map_service.Services;

public sealed class CampusMapStorage
{
    private const string EmptyFeatureCollection = "{\"type\":\"FeatureCollection\",\"features\":[]}";

    private readonly IMongoCollection<BsonDocument> _collection;
    private readonly MongoCampusOptions _options;
    private readonly ILogger<CampusMapStorage> _logger;
    private readonly object _bootstrapLock = new();
    private volatile bool _bootstrapped;

    public CampusMapStorage(MongoCampusOptions options, ILogger<CampusMapStorage> logger)
    {
        _options = options;
        _logger = logger;

        var client = new MongoClient(options.ConnectionString);
        var database = client.GetDatabase(options.DatabaseName);
        _collection = database.GetCollection<BsonDocument>(options.FeaturesCollection);

        EnsureBootstrapDocuments();
    }

    public bool IsReadOnly => false;

    public bool HasFeatureData()
    {
        EnsureBootstrapDocuments();

        var featureCollectionFilter = Builders<BsonDocument>.Filter.Eq("type", _options.FeatureCollectionType);
        var featureCollection = _collection.Find(featureCollectionFilter).Sort(Builders<BsonDocument>.Sort.Descending("updatedAtUtc")).FirstOrDefault();
        if (featureCollection is not null && featureCollection.TryGetValue("features", out var featuresValue) && featuresValue is BsonArray featuresArray && featuresArray.Count > 0)
        {
            return true;
        }

        var featureDocsFilter = Builders<BsonDocument>.Filter.Eq("type", "Feature");
        return _collection.Find(featureDocsFilter).Limit(1).FirstOrDefault() is not null;
    }

    public string Read()
    {
        EnsureBootstrapDocuments();

        var featureCollection = ReadFeatureCollectionDocument();
        if (featureCollection is not null)
        {
            return ToJson(featureCollection);
        }

        var featureDocuments = _collection
            .Find(Builders<BsonDocument>.Filter.Eq("type", "Feature"))
            .ToList();

        if (featureDocuments.Count == 0)
        {
            _logger.LogInformation("Mongo collection {Collection} does not contain campus features yet.", _options.FeaturesCollection);
            return EmptyFeatureCollection;
        }

        var normalized = new BsonDocument
        {
            ["type"] = _options.FeatureCollectionType,
            ["features"] = new BsonArray(featureDocuments.Select(NormalizeFeatureDocument))
        };

        return ToJson(normalized);
    }

    public void Write(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new ArgumentException("Campus GeoJSON payload is empty.", nameof(json));
        }

        EnsureBootstrapDocuments();

        var replacement = BsonDocument.Parse(json);
        replacement["type"] = _options.FeatureCollectionType;
        if (!replacement.Contains("features") || replacement["features"] is not BsonArray)
        {
            replacement["features"] = new BsonArray();
        }

        replacement["updatedAtUtc"] = DateTime.UtcNow;
        if (!replacement.Contains("createdAtUtc"))
        {
            replacement["createdAtUtc"] = DateTime.UtcNow;
        }

        var filter = Builders<BsonDocument>.Filter.Eq("type", _options.FeatureCollectionType);
        var existing = _collection.Find(filter).Sort(Builders<BsonDocument>.Sort.Descending("updatedAtUtc")).FirstOrDefault();
        if (existing is not null && existing.TryGetValue("_id", out var existingId))
        {
            replacement["_id"] = existingId;
        }
        else if (!replacement.Contains("_id"))
        {
            replacement["_id"] = ObjectId.GenerateNewId();
        }

        _collection.ReplaceOne(filter, replacement, new ReplaceOptions { IsUpsert = true });
        _collection.DeleteMany(Builders<BsonDocument>.Filter.Eq("type", "Feature"));
    }

    private BsonDocument? ReadFeatureCollectionDocument()
    {
        var filter = Builders<BsonDocument>.Filter.Eq("type", _options.FeatureCollectionType);
        var document = _collection
            .Find(filter)
            .Sort(Builders<BsonDocument>.Sort.Descending("updatedAtUtc"))
            .FirstOrDefault();

        if (document is null)
        {
            return null;
        }

        var payload = new BsonDocument
        {
            ["type"] = _options.FeatureCollectionType,
            ["features"] = document.GetValue("features", new BsonArray())
        };

        if (document.TryGetValue("createdAtUtc", out var createdAtUtc))
        {
            payload["createdAtUtc"] = createdAtUtc;
        }

        if (document.TryGetValue("updatedAtUtc", out var updatedAtUtc))
        {
            payload["updatedAtUtc"] = updatedAtUtc;
        }

        return payload;
    }

    private static BsonDocument NormalizeFeatureDocument(BsonDocument document)
    {
        var clone = document.DeepClone().AsBsonDocument;
        clone.Remove("_id");
        clone.Remove("createdAtUtc");
        clone.Remove("updatedAtUtc");
        clone.Remove("_bootstrap");
        clone.Remove("note");
        return clone;
    }

    private string ToJson(BsonDocument document)
        => document.ToJson(new JsonWriterSettings
        {
            OutputMode = JsonOutputMode.RelaxedExtendedJson
        });

    private void EnsureBootstrapDocuments()
    {
        if (_bootstrapped)
        {
            return;
        }

        lock (_bootstrapLock)
        {
            if (_bootstrapped)
            {
                return;
            }

            var bootstrapFilter = Builders<BsonDocument>.Filter.Eq("_bootstrap", true);
            var bootstrap = _collection.Find(bootstrapFilter).FirstOrDefault();
            if (bootstrap is null)
            {
                _collection.InsertOne(new BsonDocument
                {
                    ["_bootstrap"] = true,
                    ["createdAtUtc"] = DateTime.UtcNow,
                    ["note"] = _options.BootstrapNote
                });
            }

            _bootstrapped = true;
        }
    }
}
