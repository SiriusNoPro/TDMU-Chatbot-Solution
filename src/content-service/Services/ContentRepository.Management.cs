using System.Data.Common;
using System.Text.Json;
using content_service.Models;

namespace content_service.Services;

public partial class ContentRepository
{
    private static readonly JsonSerializerOptions AuditJsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    public Task<IReadOnlyList<FaqCategoryDto>> GetAdminFaqCategoriesAsync(string? moduleCode, string? query, bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_danh_muc_faq, ten_danh_muc, ma_phan_he, mo_ta, thu_tu_sap_xep
            FROM dbo.danh_muc_cau_hoi_thuong_gap
            WHERE 1 = 1
            """;

        var parameters = new List<DbParameter>();
        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }
        if (!string.IsNullOrWhiteSpace(moduleCode))
        {
            sql += " AND ma_phan_he = @moduleCode";
            parameters.Add(CreateParameter("@moduleCode", moduleCode.Trim()));
        }
        if (!string.IsNullOrWhiteSpace(query))
        {
            sql += " AND (ten_danh_muc LIKE @query OR mo_ta LIKE @query)";
            parameters.Add(CreateParameter("@query", $"%{query.Trim()}%"));
        }
        sql += " ORDER BY thu_tu_sap_xep, ten_danh_muc;";
        return QueryAsync(sql, ReadFaqCategory, cancellationToken, parameters);
    }

    public Task<IReadOnlyList<ProcedureCategoryDto>> GetAdminProcedureCategoriesAsync(string? query, bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_danh_muc_thu_tuc, ten_danh_muc, mo_ta, thu_tu_sap_xep
            FROM dbo.danh_muc_thu_tuc
            WHERE 1 = 1
            """;
        var parameters = new List<DbParameter>();
        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }
        if (!string.IsNullOrWhiteSpace(query))
        {
            sql += " AND (ten_danh_muc LIKE @query OR mo_ta LIKE @query)";
            parameters.Add(CreateParameter("@query", $"%{query.Trim()}%"));
        }
        sql += " ORDER BY thu_tu_sap_xep, ten_danh_muc;";
        return QueryAsync(sql, ReadProcedureCategory, cancellationToken, parameters);
    }

    public Task<IReadOnlyList<AdmissionChecklistDto>> GetAdminAdmissionChecklistsAsync(string? year, string? audience, bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_danh_sach_nhap_hoc, ten_danh_sach_nhap_hoc, nam_khoa_tuyen, doi_tuong_ap_dung, mo_ta
            FROM dbo.danh_sach_nhap_hoc
            WHERE 1 = 1
            """;
        var parameters = new List<DbParameter>();
        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }
        if (!string.IsNullOrWhiteSpace(year))
        {
            sql += " AND nam_khoa_tuyen = @year";
            parameters.Add(CreateParameter("@year", year.Trim()));
        }
        if (!string.IsNullOrWhiteSpace(audience))
        {
            sql += " AND doi_tuong_ap_dung LIKE @audience";
            parameters.Add(CreateParameter("@audience", $"%{audience.Trim()}%"));
        }
        sql += " ORDER BY ngay_tao DESC, id_danh_sach_nhap_hoc DESC;";
        return QueryAsync(sql, ReadAdmissionChecklist, cancellationToken, parameters);
    }

    public Task<IReadOnlyList<AdmissionStepDto>> GetAdminAdmissionStepsAsync(long? checklistId, string? query, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_buoc_nhap_hoc, id_danh_sach_nhap_hoc, ten_buoc, mo_ta_buoc, ho_so_can_chuan_bi,
                   thong_tin_dia_diem, id_don_vi_phuc_vu, thu_tu_sap_xep, bat_buoc
            FROM dbo.cac_buoc_nhap_hoc
            WHERE 1 = 1
            """;
        var parameters = new List<DbParameter>();
        if (checklistId.HasValue)
        {
            sql += " AND id_danh_sach_nhap_hoc = @checklistId";
            parameters.Add(CreateParameter("@checklistId", checklistId.Value));
        }
        if (!string.IsNullOrWhiteSpace(query))
        {
            sql += " AND (ten_buoc LIKE @query OR mo_ta_buoc LIKE @query OR ho_so_can_chuan_bi LIKE @query)";
            parameters.Add(CreateParameter("@query", $"%{query.Trim()}%"));
        }
        sql += " ORDER BY id_danh_sach_nhap_hoc, thu_tu_sap_xep, id_buoc_nhap_hoc;";
        return QueryAsync(sql, ReadAdmissionStep, cancellationToken, parameters);
    }

    public Task<IReadOnlyList<AdmissionScheduleDto>> GetAdminAdmissionSchedulesAsync(DateTime? from, DateTime? to, bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_lich_nhap_hoc, tieu_de, thoi_gian_bat_dau, thoi_gian_ket_thuc, thong_tin_dia_diem, ghi_chu
            FROM dbo.lich_nhap_hoc
            WHERE 1 = 1
            """;
        var parameters = new List<DbParameter>();
        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }
        if (from.HasValue)
        {
            sql += " AND thoi_gian_bat_dau >= @from";
            parameters.Add(CreateParameter("@from", from.Value));
        }
        if (to.HasValue)
        {
            sql += " AND thoi_gian_bat_dau <= @to";
            parameters.Add(CreateParameter("@to", to.Value));
        }
        sql += " ORDER BY thoi_gian_bat_dau, id_lich_nhap_hoc;";
        return QueryAsync(sql, ReadAdmissionSchedule, cancellationToken, parameters);
    }

    public Task<IReadOnlyList<TuitionPolicyDto>> GetAdminTuitionPoliciesAsync(string? year, string? programName, bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_chinh_sach_hoc_phi, tieu_de_chinh_sach, nam_khoa_tuyen, ten_chuong_trinh,
                   noi_dung_muc_phi, han_thanh_toan, ghi_chu
            FROM dbo.chinh_sach_hoc_phi
            WHERE 1 = 1
            """;
        var parameters = new List<DbParameter>();
        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }
        if (!string.IsNullOrWhiteSpace(year))
        {
            sql += " AND nam_khoa_tuyen = @year";
            parameters.Add(CreateParameter("@year", year.Trim()));
        }
        if (!string.IsNullOrWhiteSpace(programName))
        {
            sql += " AND ten_chuong_trinh LIKE @programName";
            parameters.Add(CreateParameter("@programName", $"%{programName.Trim()}%"));
        }
        sql += " ORDER BY han_thanh_toan, id_chinh_sach_hoc_phi;";
        return QueryAsync(sql, ReadTuitionPolicy, cancellationToken, parameters);
    }

    public Task<IReadOnlyList<PaymentMethodDto>> GetAdminPaymentMethodsAsync(string? query, bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_phuong_thuc_thanh_toan, ten_phuong_thuc, ten_don_vi_cung_cap, huong_dan, duong_dan_ho_tro
            FROM dbo.phuong_thuc_thanh_toan
            WHERE 1 = 1
            """;
        var parameters = new List<DbParameter>();
        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }
        if (!string.IsNullOrWhiteSpace(query))
        {
            sql += " AND (ten_phuong_thuc LIKE @query OR ten_don_vi_cung_cap LIKE @query OR huong_dan LIKE @query)";
            parameters.Add(CreateParameter("@query", $"%{query.Trim()}%"));
        }
        sql += " ORDER BY ten_phuong_thuc;";
        return QueryAsync(sql, ReadPaymentMethod, cancellationToken, parameters);
    }

    public async Task<ContentPageDto?> UpdateContentPageWorkflowAsync(long id, ContentPageWorkflowRequest request, CancellationToken cancellationToken)
    {
        var action = string.IsNullOrWhiteSpace(request.Action) ? "DRAFT" : request.Action.Trim().ToUpperInvariant();
        var status = action switch
        {
            "SUBMIT" or "SUBMIT_REVIEW" => "PENDING_REVIEW",
            "APPROVE" => "APPROVED",
            "PUBLISH" => "PUBLISHED",
            "ARCHIVE" => "ARCHIVED",
            "DRAFT" => "DRAFT",
            _ => action
        };

        const string sql = """
            UPDATE dbo.trang_noi_dung
            SET trang_thai_xuat_ban = @status,
                xuat_ban_tu = COALESCE(@publishFrom, xuat_ban_tu),
                xuat_ban_den = COALESCE(@publishTo, xuat_ban_den),
                id_nguoi_duyet_tu_auth = COALESCE(@approver, id_nguoi_duyet_tu_auth),
                ngay_cap_nhat = SYSUTCDATETIME()
            WHERE id_trang = @id;
            """;

        var affected = await ExecuteAsync(sql, cancellationToken,
            CreateParameter("@id", id),
            CreateParameter("@status", status),
            CreateParameter("@publishFrom", request.PublishFrom),
            CreateParameter("@publishTo", request.PublishTo),
            CreateParameter("@approver", request.ApproverIdFromAuth));

        return affected == 0 ? null : await GetPageByIdAsync(id, cancellationToken);
    }

    public async Task<ContentStatsDto> GetContentStatsAsync(CancellationToken cancellationToken)
    {
        var organizations = await CountAsync("SELECT COUNT(1) FROM dbo.don_vi_to_chuc;", cancellationToken);
        var pages = await CountAsync("SELECT COUNT(1) FROM dbo.trang_noi_dung;", cancellationToken);
        var faqCategories = await CountAsync("SELECT COUNT(1) FROM dbo.danh_muc_cau_hoi_thuong_gap;", cancellationToken);
        var faqs = await CountAsync("SELECT COUNT(1) FROM dbo.cau_hoi_thuong_gap;", cancellationToken);
        var procedureCategories = await CountAsync("SELECT COUNT(1) FROM dbo.danh_muc_thu_tuc;", cancellationToken);
        var procedures = await CountAsync("SELECT COUNT(1) FROM dbo.thu_tuc;", cancellationToken);
        var admissionChecklists = await CountAsync("SELECT COUNT(1) FROM dbo.danh_sach_nhap_hoc;", cancellationToken);
        var admissionSteps = await CountAsync("SELECT COUNT(1) FROM dbo.cac_buoc_nhap_hoc;", cancellationToken);
        var admissionSchedules = await CountAsync("SELECT COUNT(1) FROM dbo.lich_nhap_hoc;", cancellationToken);
        var tuitionPolicies = await CountAsync("SELECT COUNT(1) FROM dbo.chinh_sach_hoc_phi;", cancellationToken);
        var paymentMethods = await CountAsync("SELECT COUNT(1) FROM dbo.phuong_thuc_thanh_toan;", cancellationToken);
        var mediaAssets = await CountAsync("SELECT COUNT(1) FROM dbo.tep_dinh_kem_noi_dung;", cancellationToken);
        var auditLogs = await CountAsync("SELECT COUNT(1) FROM dbo.nhat_ky_kiem_toan_noi_dung;", cancellationToken);
        var versions = await CountAsync("SELECT COUNT(1) FROM dbo.lich_su_phien_ban_noi_dung;", cancellationToken);
        return new ContentStatsDto(organizations, pages, faqCategories, faqs, procedureCategories, procedures, admissionChecklists, admissionSteps, admissionSchedules, tuitionPolicies, paymentMethods, mediaAssets, auditLogs, versions);
    }

    public Task<IReadOnlyList<ContentAuditLogDto>> GetAuditLogsAsync(string? entityType, long? entityId, int take, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT TOP (@take)
                id_nhat_ky, loai_thuc_the, id_thuc_the, hanh_dong, mo_ta, du_lieu_cu_json, du_lieu_moi_json,
                id_nguoi_thuc_hien_tu_auth, ten_nguoi_thuc_hien, dia_chi_ip, user_agent, ngay_tao
            FROM dbo.nhat_ky_kiem_toan_noi_dung
            WHERE 1 = 1
            """;
        var parameters = new List<DbParameter> { CreateParameter("@take", take <= 0 ? 100 : take) };
        if (!string.IsNullOrWhiteSpace(entityType))
        {
            sql += " AND loai_thuc_the = @entityType";
            parameters.Add(CreateParameter("@entityType", entityType.Trim().ToUpperInvariant()));
        }
        if (entityId.HasValue)
        {
            sql += " AND id_thuc_the = @entityId";
            parameters.Add(CreateParameter("@entityId", entityId.Value));
        }
        sql += " ORDER BY ngay_tao DESC, id_nhat_ky DESC;";
        return QueryAsync(sql, ReadAuditLog, cancellationToken, parameters);
    }

    public Task<IReadOnlyList<ContentVersionDto>> GetVersionsAsync(string entityType, long entityId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id_phien_ban, loai_thuc_the, id_thuc_the, so_phien_ban, hanh_dong, ghi_chu, du_lieu_json, id_nguoi_tao_tu_auth, ngay_tao
            FROM dbo.lich_su_phien_ban_noi_dung
            WHERE loai_thuc_the = @entityType AND id_thuc_the = @entityId
            ORDER BY so_phien_ban DESC, id_phien_ban DESC;
            """;
        return QueryAsync(sql, ReadVersion, cancellationToken,
            new[] { CreateParameter("@entityType", entityType.Trim().ToUpperInvariant()), CreateParameter("@entityId", entityId) });
    }

    public async Task<ContentVersionDto?> GetVersionByIdAsync(long versionId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id_phien_ban, loai_thuc_the, id_thuc_the, so_phien_ban, hanh_dong, ghi_chu, du_lieu_json, id_nguoi_tao_tu_auth, ngay_tao
            FROM dbo.lich_su_phien_ban_noi_dung
            WHERE id_phien_ban = @versionId;
            """;
        var items = await QueryAsync(sql, ReadVersion, cancellationToken, new[] { CreateParameter("@versionId", versionId) });
        return items.FirstOrDefault();
    }

    public async Task WriteAuditLogAsync(string entityType, long? entityId, string action, string? description, object? oldData, object? newData, long? actorUserId, string? actorName, string? ipAddress, string? userAgent, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.nhat_ky_kiem_toan_noi_dung (
                loai_thuc_the, id_thuc_the, hanh_dong, mo_ta, du_lieu_cu_json, du_lieu_moi_json,
                id_nguoi_thuc_hien_tu_auth, ten_nguoi_thuc_hien, dia_chi_ip, user_agent)
            VALUES (
                @entityType, @entityId, @action, @description, @oldDataJson, @newDataJson,
                @actorUserId, @actorName, @ipAddress, @userAgent);
            """;

        await ExecuteAsync(sql, cancellationToken,
            CreateParameter("@entityType", entityType.Trim().ToUpperInvariant()),
            CreateParameter("@entityId", entityId),
            CreateParameter("@action", action.Trim().ToUpperInvariant()),
            CreateParameter("@description", TrimToNull(description)),
            CreateParameter("@oldDataJson", SerializeObject(oldData)),
            CreateParameter("@newDataJson", SerializeObject(newData)),
            CreateParameter("@actorUserId", actorUserId),
            CreateParameter("@actorName", TrimToNull(actorName)),
            CreateParameter("@ipAddress", TrimToNull(ipAddress)),
            CreateParameter("@userAgent", TrimToNull(userAgent)));
    }

    public async Task SaveVersionSnapshotAsync(string entityType, long entityId, string action, object data, string? note, long? creatorIdFromAuth, CancellationToken cancellationToken)
    {
        const string sql = """
            DECLARE @nextVersion INT;
            SELECT @nextVersion = ISNULL(MAX(so_phien_ban), 0) + 1
            FROM dbo.lich_su_phien_ban_noi_dung
            WHERE loai_thuc_the = @entityType AND id_thuc_the = @entityId;

            INSERT INTO dbo.lich_su_phien_ban_noi_dung (
                loai_thuc_the, id_thuc_the, so_phien_ban, hanh_dong, ghi_chu, du_lieu_json, id_nguoi_tao_tu_auth)
            VALUES (
                @entityType, @entityId, @nextVersion, @action, @note, @dataJson, @creatorId);
            """;

        await ExecuteAsync(sql, cancellationToken,
            CreateParameter("@entityType", entityType.Trim().ToUpperInvariant()),
            CreateParameter("@entityId", entityId),
            CreateParameter("@action", action.Trim().ToUpperInvariant()),
            CreateParameter("@note", TrimToNull(note)),
            CreateParameter("@dataJson", SerializeObject(data) ?? "{}"),
            CreateParameter("@creatorId", creatorIdFromAuth));
    }

    public async Task<ContentMediaDto> CreateMediaAssetAsync(
        string entityType,
        long? entityId,
        string? category,
        string displayName,
        string originalName,
        string? contentType,
        long sizeBytes,
        string publicId,
        string? folder,
        string url,
        string? previewUrl,
        string? resourceType,
        string? metadataJson,
        long? creatorIdFromAuth,
        CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.tep_dinh_kem_noi_dung (
                loai_thuc_the, id_thuc_the, danh_muc_tep, ten_hien_thi, ten_goc, loai_noi_dung, kich_thuoc_bytes,
                cloudinary_public_id, cloudinary_folder, duong_dan_tai_xuong, duong_dan_xem_truoc, loai_tai_nguyen_cloudinary,
                metadata_json, id_nguoi_tao_tu_auth)
            OUTPUT INSERTED.id_tep
            VALUES (
                @entityType, @entityId, @category, @displayName, @originalName, @contentType, @sizeBytes,
                @publicId, @folder, @url, @previewUrl, @resourceType,
                @metadataJson, @creatorId);
            """;

        var id = await InsertAsync(sql, cancellationToken,
            CreateParameter("@entityType", entityType.Trim().ToUpperInvariant()),
            CreateParameter("@entityId", entityId),
            CreateParameter("@category", TrimToNull(category)),
            CreateParameter("@displayName", TrimOrOriginal(displayName)),
            CreateParameter("@originalName", TrimOrOriginal(originalName)),
            CreateParameter("@contentType", TrimToNull(contentType)),
            CreateParameter("@sizeBytes", sizeBytes),
            CreateParameter("@publicId", TrimOrOriginal(publicId)),
            CreateParameter("@folder", TrimToNull(folder)),
            CreateParameter("@url", TrimOrOriginal(url)),
            CreateParameter("@previewUrl", TrimToNull(previewUrl)),
            CreateParameter("@resourceType", TrimToNull(resourceType)),
            CreateParameter("@metadataJson", metadataJson),
            CreateParameter("@creatorId", creatorIdFromAuth));

        var item = await GetMediaAssetByIdAsync(id, cancellationToken);
        return item ?? throw new InvalidOperationException("Failed to load created media asset.");
    }

    public Task<IReadOnlyList<ContentMediaDto>> GetMediaAssetsAsync(string? entityType, long? entityId, bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_tep, loai_thuc_the, id_thuc_the, danh_muc_tep, ten_hien_thi, ten_goc, loai_noi_dung, kich_thuoc_bytes,
                   cloudinary_public_id, cloudinary_folder, duong_dan_tai_xuong, duong_dan_xem_truoc, loai_tai_nguyen_cloudinary,
                   metadata_json, id_nguoi_tao_tu_auth, dang_hoat_dong, ngay_tao
            FROM dbo.tep_dinh_kem_noi_dung
            WHERE 1 = 1
            """;
        var parameters = new List<DbParameter>();
        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }
        if (!string.IsNullOrWhiteSpace(entityType))
        {
            sql += " AND loai_thuc_the = @entityType";
            parameters.Add(CreateParameter("@entityType", entityType.Trim().ToUpperInvariant()));
        }
        if (entityId.HasValue)
        {
            sql += " AND id_thuc_the = @entityId";
            parameters.Add(CreateParameter("@entityId", entityId.Value));
        }
        sql += " ORDER BY ngay_tao DESC, id_tep DESC;";
        return QueryAsync(sql, ReadMediaAsset, cancellationToken, parameters);
    }

    public async Task<ContentMediaDto?> GetMediaAssetByIdAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id_tep, loai_thuc_the, id_thuc_the, danh_muc_tep, ten_hien_thi, ten_goc, loai_noi_dung, kich_thuoc_bytes,
                   cloudinary_public_id, cloudinary_folder, duong_dan_tai_xuong, duong_dan_xem_truoc, loai_tai_nguyen_cloudinary,
                   metadata_json, id_nguoi_tao_tu_auth, dang_hoat_dong, ngay_tao
            FROM dbo.tep_dinh_kem_noi_dung
            WHERE id_tep = @id;
            """;
        var items = await QueryAsync(sql, ReadMediaAsset, cancellationToken, new[] { CreateParameter("@id", id) });
        return items.FirstOrDefault();
    }

    public Task<int> DeactivateMediaAssetAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.tep_dinh_kem_noi_dung
            SET dang_hoat_dong = 0
            WHERE id_tep = @id;
            """;
        return ExecuteAsync(sql, cancellationToken, CreateParameter("@id", id));
    }

    private async Task<int> CountAsync(string sql, CancellationToken cancellationToken)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(value);
    }

    private static string? SerializeObject(object? value)
    {
        if (value is null)
        {
            return null;
        }

        return value is string text ? text : JsonSerializer.Serialize(value, AuditJsonOptions);
    }

    private static ContentAuditLogDto ReadAuditLog(DbDataReader reader)
    {
        return new ContentAuditLogDto(
            reader.GetInt64(0),
            reader.GetString(1),
            GetNullableInt64(reader, 2),
            reader.GetString(3),
            GetNullableString(reader, 4),
            GetNullableString(reader, 5),
            GetNullableString(reader, 6),
            GetNullableInt64(reader, 7),
            GetNullableString(reader, 8),
            GetNullableString(reader, 9),
            GetNullableString(reader, 10),
            reader.GetDateTime(11));
    }

    private static ContentVersionDto ReadVersion(DbDataReader reader)
    {
        return new ContentVersionDto(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.GetInt64(2),
            reader.GetInt32(3),
            reader.GetString(4),
            GetNullableString(reader, 5),
            reader.GetString(6),
            GetNullableInt64(reader, 7),
            reader.GetDateTime(8));
    }

    private static ContentMediaDto ReadMediaAsset(DbDataReader reader)
    {
        return new ContentMediaDto(
            reader.GetInt64(0),
            reader.GetString(1),
            GetNullableInt64(reader, 2),
            GetNullableString(reader, 3),
            reader.GetString(4),
            reader.GetString(5),
            GetNullableString(reader, 6),
            reader.GetInt64(7),
            reader.GetString(8),
            GetNullableString(reader, 9),
            reader.GetString(10),
            GetNullableString(reader, 11),
            GetNullableString(reader, 12),
            GetNullableString(reader, 13),
            GetNullableInt64(reader, 14),
            reader.GetBoolean(15),
            reader.GetDateTime(16));
    }
}
