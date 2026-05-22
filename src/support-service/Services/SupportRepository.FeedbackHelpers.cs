using System.Data.Common;
using support_service.Models;

namespace support_service.Services;

public partial class SupportRepository
{
    private const string FeedbackSelectSql = """
        SELECT
            id_phan_hoi,
            ma_phan_hoi,
            tieu_de,
            noi_dung,
            module_lien_quan,
            loai_phan_hoi,
            diem_danh_gia,
            muc_uu_tien,
            trang_thai,
            id_nguoi_gui_tu_auth,
            ten_nguoi_gui,
            email_nguoi_gui,
            id_nguoi_duoc_phan_cong_tu_auth,
            id_phieu_ho_tro_lien_quan,
            ngay_tao,
            ngay_cap_nhat,
            ngay_xu_ly
        FROM dbo.phan_hoi_he_thong
        """;

    public Task<IReadOnlyList<FeedbackLogDto>> GetFeedbackLogsAsync(long feedbackId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id_nhat_ky_phan_hoi, id_phan_hoi, id_nguoi_thuc_hien_tu_auth, ten_nguoi_thuc_hien,
                   hanh_dong, noi_dung, ngay_tao
            FROM dbo.nhat_ky_phan_hoi
            WHERE id_phan_hoi = @feedbackId
            ORDER BY ngay_tao, id_nhat_ky_phan_hoi;
            """;

        return QueryAsync(sql, ReadFeedbackLog, cancellationToken, new[] { CreateParameter("@feedbackId", feedbackId) });
    }

    public async Task<FeedbackLogDto> AddFeedbackLogAsync(long feedbackId, FeedbackLogRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.Action, "action");

        const string sql = """
            INSERT INTO dbo.nhat_ky_phan_hoi (
                id_phan_hoi,
                id_nguoi_thuc_hien_tu_auth,
                ten_nguoi_thuc_hien,
                hanh_dong,
                noi_dung)
            OUTPUT INSERTED.id_nhat_ky_phan_hoi
            VALUES (@feedbackId, @actorId, @actorName, @action, @content);
            """;

        var id = await InsertAsync(sql, cancellationToken,
            CreateParameter("@feedbackId", feedbackId),
            CreateParameter("@actorId", request.ActorIdFromAuth),
            CreateParameter("@actorName", TrimToNull(request.ActorName)),
            CreateParameter("@action", request.Action.Trim().ToUpperInvariant()),
            CreateParameter("@content", TrimToNull(request.Content)));

        var items = await QueryAsync(
            """
            SELECT id_nhat_ky_phan_hoi, id_phan_hoi, id_nguoi_thuc_hien_tu_auth, ten_nguoi_thuc_hien,
                   hanh_dong, noi_dung, ngay_tao
            FROM dbo.nhat_ky_phan_hoi
            WHERE id_nhat_ky_phan_hoi = @id;
            """,
            ReadFeedbackLog,
            cancellationToken,
            new[] { CreateParameter("@id", id) });

        return items.First();
    }

    public async Task<FeedbackStatsDto> GetFeedbackStatsAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                COUNT(1),
                SUM(CASE WHEN trang_thai = N'NEW' THEN 1 ELSE 0 END),
                SUM(CASE WHEN trang_thai IN (N'NEW', N'IN_PROGRESS') THEN 1 ELSE 0 END),
                SUM(CASE WHEN trang_thai IN (N'RESPONDED', N'RESOLVED', N'CLOSED') THEN 1 ELSE 0 END),
                SUM(CASE WHEN diem_danh_gia IS NOT NULL AND diem_danh_gia <= 2 THEN 1 ELSE 0 END),
                SUM(CASE WHEN loai_phan_hoi = N'BUG' THEN 1 ELSE 0 END),
                SUM(CASE WHEN loai_phan_hoi = N'FEATURE_REQUEST' THEN 1 ELSE 0 END),
                AVG(CAST(diem_danh_gia AS DECIMAL(5,2)))
            FROM dbo.phan_hoi_he_thong;
            """;

        var items = await QueryAsync(sql, ReadFeedbackStats, cancellationToken);
        return items.FirstOrDefault() ?? new FeedbackStatsDto(0, 0, 0, 0, 0, 0, 0, null);
    }

    private async Task<long> InsertAsync(string sql, CancellationToken cancellationToken, params DbParameter[] parameters)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var parameter in parameters)
        {
            command.Parameters.Add(parameter);
        }

        var value = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt64(value);
    }

    private async Task<int> ExecuteAsync(string sql, CancellationToken cancellationToken, params DbParameter[] parameters)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var parameter in parameters)
        {
            command.Parameters.Add(parameter);
        }

        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static SupportTicketStatsDto ReadTicketStats(DbDataReader reader)
    {
        return new SupportTicketStatsDto(
            GetInt32FromAggregate(reader, 0),
            GetInt32FromAggregate(reader, 1),
            GetInt32FromAggregate(reader, 2),
            GetInt32FromAggregate(reader, 3),
            GetInt32FromAggregate(reader, 4),
            GetInt32FromAggregate(reader, 5),
            GetInt32FromAggregate(reader, 6),
            GetInt32FromAggregate(reader, 7));
    }

    private static FeedbackDto ReadFeedback(DbDataReader reader)
    {
        return new FeedbackDto(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            reader.GetString(5),
            GetNullableDecimal(reader, 6),
            reader.GetString(7),
            reader.GetString(8),
            GetNullableInt64(reader, 9),
            GetNullableString(reader, 10),
            GetNullableString(reader, 11),
            GetNullableInt64(reader, 12),
            GetNullableInt64(reader, 13),
            reader.GetDateTime(14),
            GetNullableDateTime(reader, 15),
            GetNullableDateTime(reader, 16));
    }

    private static FeedbackLogDto ReadFeedbackLog(DbDataReader reader)
    {
        return new FeedbackLogDto(
            reader.GetInt64(0),
            reader.GetInt64(1),
            GetNullableInt64(reader, 2),
            GetNullableString(reader, 3),
            reader.GetString(4),
            GetNullableString(reader, 5),
            reader.GetDateTime(6));
    }

    private static FeedbackStatsDto ReadFeedbackStats(DbDataReader reader)
    {
        return new FeedbackStatsDto(
            GetInt32FromAggregate(reader, 0),
            GetInt32FromAggregate(reader, 1),
            GetInt32FromAggregate(reader, 2),
            GetInt32FromAggregate(reader, 3),
            GetInt32FromAggregate(reader, 4),
            GetInt32FromAggregate(reader, 5),
            GetInt32FromAggregate(reader, 6),
            GetNullableDecimal(reader, 7));
    }

    private static string NormalizePriorityOrDefault(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "MEDIUM" : NormalizePriority(value);
    }

    private static string NormalizeFeedbackStatus(string value)
    {
        var normalized = value.Trim().ToUpperInvariant();
        if (!AllowedFeedbackStatuses.Contains(normalized))
        {
            throw new ArgumentException($"Invalid feedback status: {value}");
        }

        return normalized;
    }

    private static string NormalizeFeedbackType(string value)
    {
        var normalized = value.Trim().ToUpperInvariant();
        if (!AllowedFeedbackTypes.Contains(normalized))
        {
            throw new ArgumentException($"Invalid feedback type: {value}");
        }

        return normalized;
    }

    private static string NormalizeFeedbackTypeOrDefault(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "FEEDBACK" : NormalizeFeedbackType(value);
    }

    private static string NormalizeModule(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "GENERAL" : value.Trim().ToUpperInvariant();
    }

    private static void ValidateRating(decimal? rating)
    {
        if (rating.HasValue && (rating.Value < 1 || rating.Value > 5))
        {
            throw new ArgumentException("rating must be between 1 and 5.");
        }
    }

    private static int GetInt32FromAggregate(DbDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? 0 : Convert.ToInt32(reader.GetValue(ordinal));
    }

    private static decimal? GetNullableDecimal(DbDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : Convert.ToDecimal(reader.GetValue(ordinal));
    }
}
