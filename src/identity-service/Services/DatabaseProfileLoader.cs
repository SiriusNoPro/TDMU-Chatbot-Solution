using System.Data.Common;
using identity_service.Models;
using Microsoft.Data.SqlClient;
using Npgsql;

namespace identity_service.Services;

public static class DatabaseProfileLoader
{
    public static IReadOnlyList<UserProfile> LoadProfiles(DatabaseOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            throw new InvalidOperationException("Database connection string is missing.");
        }

        using var connection = OpenConnection(options);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                u.id_nguoi_dung,
                u.id_sso_ben_ngoai,
                u.ten_dang_nhap,
                u.ho_ten,
                r.ma_vai_tro
            FROM dbo.nguoi_dung u
            INNER JOIN dbo.vai_tro r ON r.id_vai_tro = u.id_vai_tro
            WHERE u.dang_hoat_dong = 1;
            """;

        var profiles = new List<UserProfile>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var id = reader.GetInt64(0).ToString();
            var externalId = GetNullableString(reader, 1);
            var username = GetNullableString(reader, 2);
            var displayName = GetNullableString(reader, 3) ?? username ?? externalId ?? id;
            var roleCode = GetNullableString(reader, 4) ?? "GUEST";

            profiles.Add(new UserProfile
            {
                UserId = username ?? externalId ?? id,
                DisplayName = displayName,
                Role = MapRole(roleCode)
            });
        }

        return profiles;
    }

    private static string MapRole(string roleCode)
    {
        return roleCode.ToUpperInvariant() switch
        {
            "STUDENT" => "student",
            "STAFF" => "lecturer",
            "ADMIN" => "admin",
            _ => "guest"
        };
    }

    private static string? GetNullableString(DbDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }

    private static DbConnection OpenConnection(DatabaseOptions options)
    {
        DbConnection connection = options.Provider.ToLowerInvariant() switch
        {
            "sqlserver" => new SqlConnection(options.ConnectionString),
            _ => new NpgsqlConnection(options.ConnectionString)
        };
        connection.Open();
        return connection;
    }
}
