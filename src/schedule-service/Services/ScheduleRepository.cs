using System.Data.Common;
using Microsoft.Data.SqlClient;
using schedule_service.Models;

namespace schedule_service.Services;

public partial class ScheduleRepository
{
    private readonly DatabaseOptions _options;

    public ScheduleRepository(DatabaseOptions options)
    {
        _options = options;
    }

    public async Task<bool> CanConnectAsync(CancellationToken cancellationToken)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1;";
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(value) == 1;
    }

    public Task<IReadOnlyList<SemesterDto>> GetSemestersAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id_hoc_ky, ma_hoc_ky, ten_hoc_ky, ngay_bat_dau, ngay_ket_thuc, la_hoc_ky_hien_tai
            FROM dbo.hoc_ky
            ORDER BY ngay_bat_dau DESC, id_hoc_ky DESC;
            """;

        return QueryAsync(sql, ReadSemester, cancellationToken);
    }

    public Task<IReadOnlyList<CourseDto>> GetCoursesAsync(string? query, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_mon_hoc, ma_mon_hoc, ten_mon_hoc, so_tin_chi, id_don_vi_quan_ly_tu_content
            FROM dbo.mon_hoc
            WHERE dang_hoat_dong = 1
            """;

        var parameters = new List<DbParameter>();
        if (!string.IsNullOrWhiteSpace(query))
        {
            sql += " AND (ma_mon_hoc LIKE @query OR ten_mon_hoc LIKE @query)";
            parameters.Add(CreateParameter("@query", $"%{query.Trim()}%"));
        }

        sql += " ORDER BY ten_mon_hoc, ma_mon_hoc;";
        return QueryAsync(sql, ReadCourse, cancellationToken, parameters);
    }

    public Task<IReadOnlyList<ClassSectionDto>> GetClassSectionsAsync(long? semesterId, long? courseId, long? lecturerId, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT
                s.id_lop_hoc_phan,
                s.id_mon_hoc,
                s.id_hoc_ky,
                s.ma_lop_hoc_phan,
                s.ma_lop,
                s.id_giang_vien_tu_auth,
                s.so_luong_sinh_vien_toi_da,
                c.ma_mon_hoc,
                c.ten_mon_hoc,
                t.ma_hoc_ky,
                t.ten_hoc_ky
            FROM dbo.lop_hoc_phan s
            INNER JOIN dbo.mon_hoc c ON c.id_mon_hoc = s.id_mon_hoc
            INNER JOIN dbo.hoc_ky t ON t.id_hoc_ky = s.id_hoc_ky
            WHERE s.dang_hoat_dong = 1
              AND c.dang_hoat_dong = 1
            """;

        var parameters = new List<DbParameter>();
        if (semesterId.HasValue)
        {
            sql += " AND s.id_hoc_ky = @semesterId";
            parameters.Add(CreateParameter("@semesterId", semesterId.Value));
        }

        if (courseId.HasValue)
        {
            sql += " AND s.id_mon_hoc = @courseId";
            parameters.Add(CreateParameter("@courseId", courseId.Value));
        }

        if (lecturerId.HasValue)
        {
            sql += " AND s.id_giang_vien_tu_auth = @lecturerId";
            parameters.Add(CreateParameter("@lecturerId", lecturerId.Value));
        }

        sql += " ORDER BY t.ngay_bat_dau DESC, c.ten_mon_hoc, s.ma_lop_hoc_phan;";
        return QueryAsync(sql, ReadClassSection, cancellationToken, parameters);
    }

    public Task<IReadOnlyList<ScheduleEntryDto>> GetScheduleEntriesAsync(
        long? semesterId,
        long? classSectionId,
        long? roomId,
        long? lecturerId,
        DateOnly? date,
        byte? dayOfWeek,
        CancellationToken cancellationToken)
    {
        var sql = ScheduleSelectSql + """

            WHERE l.dang_hoat_dong = 1
              AND s.dang_hoat_dong = 1
              AND c.dang_hoat_dong = 1
            """;

        var parameters = new List<DbParameter>();
        if (semesterId.HasValue)
        {
            sql += " AND s.id_hoc_ky = @semesterId";
            parameters.Add(CreateParameter("@semesterId", semesterId.Value));
        }

        if (classSectionId.HasValue)
        {
            sql += " AND l.id_lop_hoc_phan = @classSectionId";
            parameters.Add(CreateParameter("@classSectionId", classSectionId.Value));
        }

        if (roomId.HasValue)
        {
            sql += " AND l.id_phong_tu_map = @roomId";
            parameters.Add(CreateParameter("@roomId", roomId.Value));
        }

        if (lecturerId.HasValue)
        {
            sql += " AND s.id_giang_vien_tu_auth = @lecturerId";
            parameters.Add(CreateParameter("@lecturerId", lecturerId.Value));
        }

        if (date.HasValue)
        {
            sql += """

                 AND (
                    l.ngay_hoc = @date
                    OR (l.ngay_hoc IS NULL AND (l.ngay_bat_dau IS NULL OR l.ngay_bat_dau <= @date) AND (l.ngay_ket_thuc IS NULL OR l.ngay_ket_thuc >= @date))
                 )
                """;
            parameters.Add(CreateParameter("@date", date.Value.ToDateTime(TimeOnly.MinValue)));
        }

        if (dayOfWeek.HasValue)
        {
            sql += " AND l.thu_trong_tuan = @dayOfWeek";
            parameters.Add(CreateParameter("@dayOfWeek", dayOfWeek.Value));
        }

        sql += " ORDER BY COALESCE(l.ngay_hoc, l.ngay_bat_dau), l.thu_trong_tuan, l.gio_bat_dau, c.ten_mon_hoc;";
        return QueryAsync(sql, ReadScheduleEntry, cancellationToken, parameters);
    }

    private const string ScheduleSelectSql = """
        SELECT
            l.id_lich_hoc,
            l.id_lop_hoc_phan,
            l.id_phong_tu_map,
            l.ngay_hoc,
            l.thu_trong_tuan,
            l.gio_bat_dau,
            l.gio_ket_thuc,
            l.ngay_bat_dau,
            l.ngay_ket_thuc,
            l.ghi_chu,
            s.ma_lop_hoc_phan,
            s.ma_lop,
            c.id_mon_hoc,
            c.ma_mon_hoc,
            c.ten_mon_hoc,
            t.id_hoc_ky,
            t.ma_hoc_ky,
            t.ten_hoc_ky,
            s.id_giang_vien_tu_auth
        FROM dbo.lich_hoc l
        INNER JOIN dbo.lop_hoc_phan s ON s.id_lop_hoc_phan = l.id_lop_hoc_phan
        INNER JOIN dbo.mon_hoc c ON c.id_mon_hoc = s.id_mon_hoc
        INNER JOIN dbo.hoc_ky t ON t.id_hoc_ky = s.id_hoc_ky
        """;

    private async Task<IReadOnlyList<T>> QueryAsync<T>(
        string sql,
        Func<DbDataReader, T> map,
        CancellationToken cancellationToken,
        IEnumerable<DbParameter>? parameters = null)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        if (parameters != null)
        {
            foreach (var parameter in parameters)
            {
                command.Parameters.Add(parameter);
            }
        }

        var items = new List<T>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(map(reader));
        }

        return items;
    }

    private async Task<DbConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            throw new InvalidOperationException("Schedule database is disabled.");
        }

        if (string.IsNullOrWhiteSpace(_options.ConnectionString))
        {
            throw new InvalidOperationException("Schedule database connection string is missing.");
        }

        if (!string.Equals(_options.Provider, "sqlserver", StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("schedule-service currently supports sqlserver provider.");
        }

        var connection = new SqlConnection(_options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private static DbParameter CreateParameter(string name, object? value)
    {
        return new SqlParameter(name, value ?? DBNull.Value);
    }

    private static SemesterDto ReadSemester(DbDataReader reader)
    {
        return new SemesterDto(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.GetString(2),
            DateOnly.FromDateTime(reader.GetDateTime(3)),
            DateOnly.FromDateTime(reader.GetDateTime(4)),
            reader.GetBoolean(5));
    }

    private static CourseDto ReadCourse(DbDataReader reader)
    {
        return new CourseDto(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.GetString(2),
            GetNullableInt32(reader, 3),
            GetNullableInt64(reader, 4));
    }

    private static ClassSectionDto ReadClassSection(DbDataReader reader)
    {
        return new ClassSectionDto(
            reader.GetInt64(0),
            reader.GetInt64(1),
            reader.GetInt64(2),
            reader.GetString(3),
            GetNullableString(reader, 4),
            GetNullableInt64(reader, 5),
            GetNullableInt32(reader, 6),
            reader.GetString(7),
            reader.GetString(8),
            reader.GetString(9),
            reader.GetString(10));
    }

    private static ScheduleEntryDto ReadScheduleEntry(DbDataReader reader)
    {
        return new ScheduleEntryDto(
            reader.GetInt64(0),
            reader.GetInt64(1),
            reader.GetInt64(2),
            GetNullableDateOnly(reader, 3),
            GetNullableByte(reader, 4),
            GetTimeOnly(reader, 5),
            GetTimeOnly(reader, 6),
            GetNullableDateOnly(reader, 7),
            GetNullableDateOnly(reader, 8),
            GetNullableString(reader, 9),
            reader.GetString(10),
            GetNullableString(reader, 11),
            reader.GetInt64(12),
            reader.GetString(13),
            reader.GetString(14),
            reader.GetInt64(15),
            reader.GetString(16),
            reader.GetString(17),
            GetNullableInt64(reader, 18));
    }

    private static string? GetNullableString(DbDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }

    private static int? GetNullableInt32(DbDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetInt32(ordinal);
    }

    private static long? GetNullableInt64(DbDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetInt64(ordinal);
    }

    private static byte? GetNullableByte(DbDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetByte(ordinal);
    }

    private static DateOnly? GetNullableDateOnly(DbDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : DateOnly.FromDateTime(reader.GetDateTime(ordinal));
    }

    private static TimeOnly GetTimeOnly(DbDataReader reader, int ordinal)
    {
        return TimeOnly.FromTimeSpan((TimeSpan)reader.GetValue(ordinal));
    }
}
