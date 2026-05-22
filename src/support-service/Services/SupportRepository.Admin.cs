using System.Data.Common;
using support_service.Models;

namespace support_service.Services;

public partial class SupportRepository
{
    private static readonly HashSet<string> AllowedFeedbackStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "NEW", "IN_PROGRESS", "RESPONDED", "RESOLVED", "CLOSED"
    };

    private static readonly HashSet<string> AllowedFeedbackTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "FEEDBACK", "BUG", "FEATURE_REQUEST", "RATING", "INTERNAL"
    };

    public async Task<SupportCategoryDto?> GetCategoryByIdAsync(long id, bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_danh_muc_ho_tro, ten_danh_muc, mo_ta, id_don_vi_xu_ly_tu_content, muc_uu_tien_mac_dinh, dang_hoat_dong
            FROM dbo.danh_muc_ho_tro
            WHERE id_danh_muc_ho_tro = @id
            """;

        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }

        sql += ";";
        var items = await QueryAsync(sql, ReadCategory, cancellationToken, new[] { CreateParameter("@id", id) });
        return items.FirstOrDefault();
    }

    public async Task<SupportCategoryDto?> CreateCategoryAsync(UpsertSupportCategoryRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.Name, "name");

        const string sql = """
            INSERT INTO dbo.danh_muc_ho_tro (
                ten_danh_muc,
                mo_ta,
                id_don_vi_xu_ly_tu_content,
                muc_uu_tien_mac_dinh,
                id_nguoi_tao_tu_auth,
                dang_hoat_dong)
            OUTPUT INSERTED.id_danh_muc_ho_tro
            VALUES (@name, @description, @handlingUnitId, @priority, @creator, @active);
            """;

        var id = await InsertAsync(sql, cancellationToken,
            CreateParameter("@name", request.Name.Trim()),
            CreateParameter("@description", TrimToNull(request.Description)),
            CreateParameter("@handlingUnitId", request.HandlingUnitIdFromContent),
            CreateParameter("@priority", NormalizePriorityOrDefault(request.DefaultPriority)),
            CreateParameter("@creator", request.CreatorIdFromAuth),
            CreateParameter("@active", request.Active));

        return await GetCategoryByIdAsync(id, true, cancellationToken);
    }

    public async Task<SupportCategoryDto?> UpdateCategoryAsync(long id, UpsertSupportCategoryRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.Name, "name");

        const string sql = """
            UPDATE dbo.danh_muc_ho_tro
            SET ten_danh_muc = @name,
                mo_ta = @description,
                id_don_vi_xu_ly_tu_content = @handlingUnitId,
                muc_uu_tien_mac_dinh = @priority,
                dang_hoat_dong = @active
            WHERE id_danh_muc_ho_tro = @id;
            """;

        var affected = await ExecuteAsync(sql, cancellationToken,
            CreateParameter("@id", id),
            CreateParameter("@name", request.Name.Trim()),
            CreateParameter("@description", TrimToNull(request.Description)),
            CreateParameter("@handlingUnitId", request.HandlingUnitIdFromContent),
            CreateParameter("@priority", NormalizePriorityOrDefault(request.DefaultPriority)),
            CreateParameter("@active", request.Active));

        return affected == 0 ? null : await GetCategoryByIdAsync(id, true, cancellationToken);
    }

    public Task<int> DeleteCategoryAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.danh_muc_ho_tro
            SET dang_hoat_dong = 0
            WHERE id_danh_muc_ho_tro = @id;
            """;

        return ExecuteAsync(sql, cancellationToken, CreateParameter("@id", id));
    }

    public async Task<SupportTicketStatsDto> GetTicketStatsAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                COUNT(1),
                SUM(CASE WHEN trang_thai_hien_tai = N'NEW' THEN 1 ELSE 0 END),
                SUM(CASE WHEN trang_thai_hien_tai = N'IN_PROGRESS' THEN 1 ELSE 0 END),
                SUM(CASE WHEN muc_uu_tien = N'URGENT' THEN 1 ELSE 0 END),
                SUM(CASE WHEN trang_thai_hien_tai = N'RESOLVED' THEN 1 ELSE 0 END),
                SUM(CASE WHEN trang_thai_hien_tai = N'CLOSED' THEN 1 ELSE 0 END),
                SUM(CASE WHEN trang_thai_hien_tai = N'CANCELLED' THEN 1 ELSE 0 END),
                SUM(CASE WHEN id_nguoi_duoc_phan_cong_tu_auth IS NULL AND id_don_vi_duoc_phan_cong_tu_content IS NULL THEN 1 ELSE 0 END)
            FROM dbo.phieu_ho_tro;
            """;

        var stats = await QueryAsync(sql, ReadTicketStats, cancellationToken);
        return stats.FirstOrDefault() ?? new SupportTicketStatsDto(0, 0, 0, 0, 0, 0, 0, 0);
    }

    public Task<IReadOnlyList<FeedbackDto>> GetFeedbacksAsync(
        string? status,
        string? type,
        string? module,
        string? priority,
        string? query,
        CancellationToken cancellationToken)
    {
        var sql = FeedbackSelectSql + " WHERE 1 = 1";
        var parameters = new List<DbParameter>();

        if (!string.IsNullOrWhiteSpace(status))
        {
            sql += " AND trang_thai = @status";
            parameters.Add(CreateParameter("@status", NormalizeFeedbackStatus(status)));
        }

        if (!string.IsNullOrWhiteSpace(type))
        {
            sql += " AND loai_phan_hoi = @type";
            parameters.Add(CreateParameter("@type", NormalizeFeedbackType(type)));
        }

        if (!string.IsNullOrWhiteSpace(module))
        {
            sql += " AND module_lien_quan = @module";
            parameters.Add(CreateParameter("@module", module.Trim().ToUpperInvariant()));
        }

        if (!string.IsNullOrWhiteSpace(priority))
        {
            sql += " AND muc_uu_tien = @priority";
            parameters.Add(CreateParameter("@priority", NormalizePriority(priority)));
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            sql += " AND (ma_phan_hoi LIKE @query OR tieu_de LIKE @query OR noi_dung LIKE @query OR ten_nguoi_gui LIKE @query)";
            parameters.Add(CreateParameter("@query", $"%{query.Trim()}%"));
        }

        sql += " ORDER BY ngay_tao DESC, id_phan_hoi DESC;";
        return QueryAsync(sql, ReadFeedback, cancellationToken, parameters);
    }

    public async Task<FeedbackDto?> GetFeedbackByIdAsync(long id, CancellationToken cancellationToken)
    {
        var items = await QueryAsync(
            FeedbackSelectSql + " WHERE id_phan_hoi = @id;",
            ReadFeedback,
            cancellationToken,
            new[] { CreateParameter("@id", id) });

        return items.FirstOrDefault();
    }

    public async Task<FeedbackDto> CreateFeedbackAsync(CreateFeedbackRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.Title, "title");
        ValidateRequired(request.Content, "content");
        ValidateRating(request.Rating);

        const string sql = """
            DECLARE @newFeedback TABLE (id_phan_hoi BIGINT);

            INSERT INTO dbo.phan_hoi_he_thong (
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
                id_phieu_ho_tro_lien_quan)
            OUTPUT INSERTED.id_phan_hoi INTO @newFeedback
            VALUES (
                CONCAT(N'FB-TEMP-', CONVERT(NVARCHAR(36), NEWID())),
                @title,
                @content,
                @module,
                @type,
                @rating,
                @priority,
                N'NEW',
                @senderId,
                @senderName,
                @senderEmail,
                @assignedUserId,
                @relatedTicketId);

            UPDATE f
            SET ma_phan_hoi = CONCAT(N'FB-', FORMAT(f.ngay_tao, N'yyyyMMdd'), N'-', FORMAT(f.id_phan_hoi, N'000000'))
            FROM dbo.phan_hoi_he_thong f
            INNER JOIN @newFeedback n ON n.id_phan_hoi = f.id_phan_hoi;

            SELECT id_phan_hoi FROM @newFeedback;
            """;

        var id = await InsertAsync(sql, cancellationToken,
            CreateParameter("@title", request.Title.Trim()),
            CreateParameter("@content", request.Content.Trim()),
            CreateParameter("@module", NormalizeModule(request.Module)),
            CreateParameter("@type", NormalizeFeedbackTypeOrDefault(request.Type)),
            CreateParameter("@rating", request.Rating),
            CreateParameter("@priority", NormalizePriorityOrDefault(request.Priority)),
            CreateParameter("@senderId", request.SenderIdFromAuth),
            CreateParameter("@senderName", TrimToNull(request.SenderName)),
            CreateParameter("@senderEmail", TrimToNull(request.SenderEmail)),
            CreateParameter("@assignedUserId", request.AssignedUserIdFromAuth),
            CreateParameter("@relatedTicketId", request.RelatedTicketId));

        await AddFeedbackLogAsync(id, new FeedbackLogRequest
        {
            ActorIdFromAuth = request.SenderIdFromAuth,
            ActorName = request.SenderName,
            Action = "CREATED",
            Content = "Feedback created."
        }, cancellationToken);

        return await GetFeedbackByIdAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("Created feedback could not be loaded.");
    }

    public async Task<FeedbackDto?> UpdateFeedbackAsync(long id, UpdateFeedbackRequest request, CancellationToken cancellationToken)
    {
        var assignments = new List<string>();
        var parameters = new List<DbParameter> { CreateParameter("@id", id) };

        string? status = null;
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            status = NormalizeFeedbackStatus(request.Status);
            assignments.Add("trang_thai = @status");
            assignments.Add("ngay_xu_ly = CASE WHEN @status IN (N'RESPONDED', N'RESOLVED', N'CLOSED') THEN COALESCE(ngay_xu_ly, SYSUTCDATETIME()) ELSE ngay_xu_ly END");
            parameters.Add(CreateParameter("@status", status));
        }

        if (!string.IsNullOrWhiteSpace(request.Priority))
        {
            assignments.Add("muc_uu_tien = @priority");
            parameters.Add(CreateParameter("@priority", NormalizePriority(request.Priority)));
        }

        if (request.AssignedUserIdFromAuth.HasValue)
        {
            assignments.Add("id_nguoi_duoc_phan_cong_tu_auth = @assignedUserId");
            parameters.Add(CreateParameter("@assignedUserId", request.AssignedUserIdFromAuth.Value));
        }

        if (assignments.Count == 0)
        {
            return await GetFeedbackByIdAsync(id, cancellationToken);
        }

        var affected = await ExecuteAsync($"""
            UPDATE dbo.phan_hoi_he_thong
            SET {string.Join(", ", assignments)},
                ngay_cap_nhat = SYSUTCDATETIME()
            WHERE id_phan_hoi = @id;
            """, cancellationToken, parameters.ToArray());

        if (affected == 0)
        {
            return null;
        }

        var action = status == null ? "UPDATED" : $"STATUS_{status}";
        await AddFeedbackLogAsync(id, new FeedbackLogRequest
        {
            ActorIdFromAuth = request.ActorIdFromAuth,
            ActorName = request.ActorName,
            Action = action,
            Content = request.AdminNote
        }, cancellationToken);
        return await GetFeedbackByIdAsync(id, cancellationToken);
    }
}
