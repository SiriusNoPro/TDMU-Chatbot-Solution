namespace schedule_service.Services;

public record DatabaseOptions(bool Enabled, string Provider, string ConnectionString)
{
    public static DatabaseOptions FromConfig(IConfiguration config)
    {
        var enabled = bool.TryParse(config["Database:Enabled"], out var parsedEnabled) && parsedEnabled;
        var provider = config["Database:Provider"] ?? "sqlserver";
        var connectionString = config["Database:ConnectionString"];
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = config.GetConnectionString("SqlServer");
        }

        return new DatabaseOptions(enabled, provider, connectionString ?? string.Empty);
    }
}
