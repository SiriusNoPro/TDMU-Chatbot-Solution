using System.Data.Common;
using support_service.Models;

namespace support_service.Services;

public partial class SupportRepository
{
    public async Task<TicketLogDto> AddTicketLogAsync(long ticketId, TicketLogRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.Action, "action");

        const string sql = """
            INSERT INTO dbo.nhat_ky_phieu_ho_tro (
                id_phieu_ho_tro,
                id_nguoi_thuc_hien_tu_auth,
                ten_nguoi_thuc_hien,
                hanh_dong,
                noi_dung)
            OUTPUT INSERTED.id_nhat_ky_phieu_ho_tro
            VALUES (@ticketId, @actorId, @actorName, @action, @content);
            """;

        var id = await InsertAsync(sql, cancellationToken,
            CreateParameter("@ticketId", ticketId),
            CreateParameter("@actorId", request.ActorIdFromAuth),
            CreateParameter("@actorName", TrimToNull(request.ActorName)),
            CreateParameter("@action", request.Action.Trim().ToUpperInvariant()),
            CreateParameter("@content", TrimToNull(request.Content)));

        var items = await QueryAsync(
            """
            SELECT id_nhat_ky_phieu_ho_tro, id_phieu_ho_tro, id_nguoi_thuc_hien_tu_auth, ten_nguoi_thuc_hien,
                   hanh_dong, noi_dung, ngay_tao
            FROM dbo.nhat_ky_phieu_ho_tro
            WHERE id_nhat_ky_phieu_ho_tro = @id;
            """,
            ReadTicketLog,
            cancellationToken,
            new[] { CreateParameter("@id", id) });

        return items.First();
    }

    public Task<IReadOnlyList<TicketLogDto>> GetTicketLogsAsync(long ticketId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id_nhat_ky_phieu_ho_tro, id_phieu_ho_tro, id_nguoi_thuc_hien_tu_auth, ten_nguoi_thuc_hien,
                   hanh_dong, noi_dung, ngay_tao
            FROM dbo.nhat_ky_phieu_ho_tro
            WHERE id_phieu_ho_tro = @ticketId
            ORDER BY ngay_tao DESC, id_nhat_ky_phieu_ho_tro DESC;
            """;

        return QueryAsync(sql, ReadTicketLog, cancellationToken, new[] { CreateParameter("@ticketId", ticketId) });
    }

    public async Task<PagedResult<SupportTicketDto>> GetAdminTicketsPageAsync(
        string? status,
        string? priority,
        long? categoryId,
        long? assignedUserId,
        string? requesterEmail,
        string? query,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var whereSql = " WHERE 1 = 1";
        var parameters = new List<DbParameter>();

        if (!string.IsNullOrWhiteSpace(status))
        {
            whereSql += " AND t.trang_thai_hien_tai = @status";
            parameters.Add(CreateParameter("@status", NormalizeStatus(status)));
        }

        if (!string.IsNullOrWhiteSpace(priority))
        {
            whereSql += " AND t.muc_uu_tien = @priority";
            parameters.Add(CreateParameter("@priority", NormalizePriority(priority)));
        }

        if (categoryId.HasValue)
        {
            whereSql += " AND t.id_danh_muc_ho_tro = @categoryId";
            parameters.Add(CreateParameter("@categoryId", categoryId.Value));
        }

        if (assignedUserId.HasValue)
        {
            whereSql += " AND t.id_nguoi_duoc_phan_cong_tu_auth = @assignedUserId";
            parameters.Add(CreateParameter("@assignedUserId", assignedUserId.Value));
        }

        if (!string.IsNullOrWhiteSpace(requesterEmail))
        {
            whereSql += " AND t.email_nguoi_gui = @requesterEmail";
            parameters.Add(CreateParameter("@requesterEmail", NormalizeEmailOrNull(requesterEmail)));
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            whereSql += " AND (t.ma_phieu_ho_tro LIKE @query OR t.chu_de LIKE @query OR t.mo_ta LIKE @query OR t.ten_nguoi_gui LIKE @query OR t.email_nguoi_gui LIKE @query)";
            parameters.Add(CreateParameter("@query", $"%{query.Trim()}%"));
        }

        var countSql = "SELECT COUNT(1) FROM dbo.phieu_ho_tro t INNER JOIN dbo.danh_muc_ho_tro c ON c.id_danh_muc_ho_tro = t.id_danh_muc_ho_tro" + whereSql + ";";
        var total = await ExecuteScalarIntAsync(countSql, cancellationToken, parameters.ToArray());

        var listSql = TicketSelectSql + whereSql + @"
            ORDER BY t.ngay_tao DESC, t.id_phieu_ho_tro DESC
            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;";

        parameters.Add(CreateParameter("@offset", (page - 1) * pageSize));
        parameters.Add(CreateParameter("@pageSize", pageSize));
        var items = await QueryAsync(listSql, ReadTicket, cancellationToken, parameters);
        return new PagedResult<SupportTicketDto>(items, page, pageSize, total);
    }

    public async Task<PagedResult<FeedbackDto>> GetAdminFeedbacksPageAsync(
        string? status,
        string? type,
        string? module,
        string? priority,
        string? query,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var whereSql = " WHERE 1 = 1";
        var parameters = new List<DbParameter>();

        if (!string.IsNullOrWhiteSpace(status))
        {
            whereSql += " AND trang_thai = @status";
            parameters.Add(CreateParameter("@status", NormalizeFeedbackStatus(status)));
        }
        if (!string.IsNullOrWhiteSpace(type))
        {
            whereSql += " AND loai_phan_hoi = @type";
            parameters.Add(CreateParameter("@type", NormalizeFeedbackType(type)));
        }
        if (!string.IsNullOrWhiteSpace(module))
        {
            whereSql += " AND module_lien_quan = @module";
            parameters.Add(CreateParameter("@module", module.Trim().ToUpperInvariant()));
        }
        if (!string.IsNullOrWhiteSpace(priority))
        {
            whereSql += " AND muc_uu_tien = @priority";
            parameters.Add(CreateParameter("@priority", NormalizePriority(priority)));
        }
        if (!string.IsNullOrWhiteSpace(query))
        {
            whereSql += " AND (ma_phan_hoi LIKE @query OR tieu_de LIKE @query OR noi_dung LIKE @query OR ten_nguoi_gui LIKE @query)";
            parameters.Add(CreateParameter("@query", $"%{query.Trim()}%"));
        }

        var countSql = "SELECT COUNT(1) FROM dbo.phan_hoi_he_thong" + whereSql + ";";
        var total = await ExecuteScalarIntAsync(countSql, cancellationToken, parameters.ToArray());

        var listSql = FeedbackSelectSql + whereSql + @"
            ORDER BY ngay_tao DESC, id_phan_hoi DESC
            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;";

        parameters.Add(CreateParameter("@offset", (page - 1) * pageSize));
        parameters.Add(CreateParameter("@pageSize", pageSize));
        var items = await QueryAsync(listSql, ReadFeedback, cancellationToken, parameters);
        return new PagedResult<FeedbackDto>(items, page, pageSize, total);
    }

    public async Task<SupportTicketDto?> ApplyTicketWorkflowAsync(long ticketId, UpdateSupportTicketRequest request, CancellationToken cancellationToken)
    {
        var ticket = await UpdateTicketAsync(ticketId, request, cancellationToken);
        if (ticket == null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(request.ResolutionNote))
        {
            await AddMessageAsync(ticketId, new CreateSupportMessageRequest
            {
                SenderIdFromAuth = request.ActorIdFromAuth,
                SenderDisplayName = request.ActorName,
                Content = request.ResolutionNote,
                InternalNote = true,
                SenderEmail = null
            }, cancellationToken);
        }
        else if (!string.IsNullOrWhiteSpace(request.StatusReason))
        {
            await AddMessageAsync(ticketId, new CreateSupportMessageRequest
            {
                SenderIdFromAuth = request.ActorIdFromAuth,
                SenderDisplayName = request.ActorName,
                Content = request.StatusReason,
                InternalNote = true,
                SenderEmail = null
            }, cancellationToken);
        }

        var actions = new List<string>();
        if (!string.IsNullOrWhiteSpace(request.Status)) actions.Add($"STATUS_{request.Status.Trim().ToUpperInvariant()}");
        if (!string.IsNullOrWhiteSpace(request.Priority)) actions.Add($"PRIORITY_{request.Priority.Trim().ToUpperInvariant()}");
        if (request.AssignedUserIdFromAuth.HasValue) actions.Add("ASSIGNED");
        if (request.AssignedUnitIdFromContent.HasValue) actions.Add("UNIT_ASSIGNED");
        if (actions.Count == 0) actions.Add("UPDATED");

        await AddTicketLogAsync(ticketId, new TicketLogRequest
        {
            ActorIdFromAuth = request.ActorIdFromAuth,
            ActorName = request.ActorName,
            Action = string.Join("+", actions),
            Content = request.ResolutionNote ?? request.StatusReason
        }, cancellationToken);

        return await GetTicketByIdAsync(ticketId, cancellationToken);
    }

    public async Task<SupportMessageDto> AddAdminTicketReplyAsync(long ticketId, CreateSupportMessageRequest request, CancellationToken cancellationToken)
    {
        var message = await AddMessageAsync(ticketId, request, cancellationToken);
        await AddTicketLogAsync(ticketId, new TicketLogRequest
        {
            ActorIdFromAuth = request.SenderIdFromAuth,
            ActorName = request.SenderDisplayName,
            Action = request.InternalNote ? "INTERNAL_NOTE" : "REPLIED",
            Content = request.Content
        }, cancellationToken);
        return message;
    }

    public async Task<FeedbackDto?> ApplyFeedbackWorkflowAsync(long feedbackId, UpdateFeedbackRequest request, CancellationToken cancellationToken)
    {
        return await UpdateFeedbackAsync(feedbackId, request, cancellationToken);
    }

    public async Task<FeedbackLogDto> AddAdminFeedbackReplyAsync(long feedbackId, FeedbackLogRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Action))
        {
            request.Action = "REPLIED";
        }

        return await AddFeedbackLogAsync(feedbackId, request, cancellationToken);
    }

    public async Task<SupportReportSummaryDto> GetReportSummaryAsync(CancellationToken cancellationToken)
    {
        var ticketStats = await GetTicketStatsAsync(cancellationToken);
        var feedbackStats = await GetFeedbackStatsAsync(cancellationToken);
        var categoryCounts = await QueryAsync(
            """
            SELECT
                COUNT(1) AS total_categories,
                SUM(CASE WHEN dang_hoat_dong = 1 THEN 1 ELSE 0 END) AS active_categories
            FROM dbo.danh_muc_ho_tro;
            """,
            r => (Total: GetInt32FromAggregate(r, 0), Active: GetInt32FromAggregate(r, 1)),
            cancellationToken);

        var attachmentCounts = await QueryAsync(
            """
            SELECT
                COUNT(DISTINCT id_phieu_ho_tro) AS tickets_with_attachments,
                (SELECT COUNT(1) FROM dbo.phan_hoi_he_thong WHERE id_phieu_ho_tro_lien_quan IS NOT NULL) AS feedback_linked_tickets
            FROM dbo.tep_dinh_kem_phieu_ho_tro;
            """,
            r => (TicketsWithAttachments: GetInt32FromAggregate(r, 0), FeedbackLinkedToTickets: GetInt32FromAggregate(r, 1)),
            cancellationToken);

        var categories = categoryCounts.FirstOrDefault();
        var attachments = attachmentCounts.FirstOrDefault();
        return new SupportReportSummaryDto(
            ticketStats,
            feedbackStats,
            categories.Total,
            categories.Active,
            attachments.TicketsWithAttachments,
            attachments.FeedbackLinkedToTickets);
    }

    private async Task<int> ExecuteScalarIntAsync(string sql, CancellationToken cancellationToken, params DbParameter[] parameters)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var parameter in parameters)
        {
            command.Parameters.Add(parameter);
        }

        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value);
    }

    private static TicketLogDto ReadTicketLog(DbDataReader reader)
    {
        return new TicketLogDto(
            reader.GetInt64(0),
            reader.GetInt64(1),
            GetNullableInt64(reader, 2),
            GetNullableString(reader, 3),
            reader.GetString(4),
            GetNullableString(reader, 5),
            reader.GetDateTime(6));
    }
}
