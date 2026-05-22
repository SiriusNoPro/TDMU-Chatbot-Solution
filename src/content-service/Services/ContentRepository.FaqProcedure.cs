using System.Data.Common;
using content_service.Models;

namespace content_service.Services;

public partial class ContentRepository
{
    public async Task<FaqCategoryDto?> GetFaqCategoryByIdAsync(int id, bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_danh_muc_faq, ten_danh_muc, ma_phan_he, mo_ta, thu_tu_sap_xep
            FROM dbo.danh_muc_cau_hoi_thuong_gap
            WHERE id_danh_muc_faq = @id
            """;

        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }

        sql += ";";
        var items = await QueryAsync(sql, ReadFaqCategory, cancellationToken, new[] { CreateParameter("@id", id) });
        return items.FirstOrDefault();
    }

    public async Task<FaqCategoryDto?> CreateFaqCategoryAsync(UpsertFaqCategoryRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.danh_muc_cau_hoi_thuong_gap (
                ten_danh_muc,
                ma_phan_he,
                mo_ta,
                thu_tu_sap_xep,
                id_nguoi_tao_tu_auth)
            OUTPUT INSERTED.id_danh_muc_faq
            VALUES (@name, @moduleCode, @description, @sortOrder, @creator);
            """;

        var id = (int)await InsertAsync(sql, cancellationToken,
            CreateParameter("@name", TrimOrOriginal(request.Name)),
            CreateParameter("@moduleCode", TrimOrOriginal(request.ModuleCode)),
            CreateParameter("@description", TrimToNull(request.Description)),
            CreateParameter("@sortOrder", request.SortOrder),
            CreateParameter("@creator", request.CreatorIdFromAuth));

        return await GetFaqCategoryByIdAsync(id, true, cancellationToken);
    }

    public async Task<FaqCategoryDto?> UpdateFaqCategoryAsync(int id, UpsertFaqCategoryRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.danh_muc_cau_hoi_thuong_gap
            SET ten_danh_muc = @name,
                ma_phan_he = @moduleCode,
                mo_ta = @description,
                thu_tu_sap_xep = @sortOrder,
                dang_hoat_dong = 1
            WHERE id_danh_muc_faq = @id;
            """;

        var affected = await ExecuteAsync(sql, cancellationToken,
            CreateParameter("@id", id),
            CreateParameter("@name", TrimOrOriginal(request.Name)),
            CreateParameter("@moduleCode", TrimOrOriginal(request.ModuleCode)),
            CreateParameter("@description", TrimToNull(request.Description)),
            CreateParameter("@sortOrder", request.SortOrder));

        return affected == 0 ? null : await GetFaqCategoryByIdAsync(id, true, cancellationToken);
    }

    public Task<int> DeleteFaqCategoryAsync(int id, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.danh_muc_cau_hoi_thuong_gap
            SET dang_hoat_dong = 0
            WHERE id_danh_muc_faq = @id;
            """;

        return ExecuteAsync(sql, cancellationToken, CreateParameter("@id", id));
    }

    public Task<IReadOnlyList<FaqDto>> GetAdminFaqsAsync(string? moduleCode, int? categoryId, string? query, CancellationToken cancellationToken)
    {
        return GetFaqsInternalAsync(moduleCode, categoryId, query, true, cancellationToken);
    }

    public async Task<FaqDto?> GetFaqByIdAsync(long id, bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_faq, id_danh_muc_faq, cau_hoi, cau_tra_loi, ma_phan_he, pham_vi_hien_thi, thu_tu_sap_xep
            FROM dbo.cau_hoi_thuong_gap
            WHERE id_faq = @id
            """;

        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }

        sql += ";";
        var items = await QueryAsync(sql, ReadFaq, cancellationToken, new[] { CreateParameter("@id", id) });
        return items.FirstOrDefault();
    }

    public async Task<FaqDto?> CreateFaqAsync(UpsertFaqRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.cau_hoi_thuong_gap (
                id_danh_muc_faq,
                cau_hoi,
                cau_tra_loi,
                ma_phan_he,
                pham_vi_hien_thi,
                thu_tu_sap_xep,
                id_nguoi_tao_tu_auth,
                id_nguoi_duyet_tu_auth)
            OUTPUT INSERTED.id_faq
            VALUES (
                @categoryId,
                @question,
                @answer,
                @moduleCode,
                @visibility,
                @sortOrder,
                @creator,
                @approver);
            """;

        var id = await InsertAsync(sql, cancellationToken,
            CreateParameter("@categoryId", request.CategoryId),
            CreateParameter("@question", TrimOrOriginal(request.Question)),
            CreateParameter("@answer", request.Answer),
            CreateParameter("@moduleCode", TrimOrOriginal(request.ModuleCode)),
            CreateParameter("@visibility", NormalizeVisibility(request.Visibility)),
            CreateParameter("@sortOrder", request.SortOrder),
            CreateParameter("@creator", request.CreatorIdFromAuth),
            CreateParameter("@approver", request.ApproverIdFromAuth));

        return await GetFaqByIdAsync(id, true, cancellationToken);
    }

    public async Task<FaqDto?> UpdateFaqAsync(long id, UpsertFaqRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.cau_hoi_thuong_gap
            SET id_danh_muc_faq = @categoryId,
                cau_hoi = @question,
                cau_tra_loi = @answer,
                ma_phan_he = @moduleCode,
                pham_vi_hien_thi = @visibility,
                thu_tu_sap_xep = @sortOrder,
                dang_hoat_dong = 1,
                id_nguoi_duyet_tu_auth = @approver,
                ngay_cap_nhat = SYSUTCDATETIME()
            WHERE id_faq = @id;
            """;

        var affected = await ExecuteAsync(sql, cancellationToken,
            CreateParameter("@id", id),
            CreateParameter("@categoryId", request.CategoryId),
            CreateParameter("@question", TrimOrOriginal(request.Question)),
            CreateParameter("@answer", request.Answer),
            CreateParameter("@moduleCode", TrimOrOriginal(request.ModuleCode)),
            CreateParameter("@visibility", NormalizeVisibility(request.Visibility)),
            CreateParameter("@sortOrder", request.SortOrder),
            CreateParameter("@approver", request.ApproverIdFromAuth));

        return affected == 0 ? null : await GetFaqByIdAsync(id, true, cancellationToken);
    }

    public Task<int> DeleteFaqAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.cau_hoi_thuong_gap
            SET dang_hoat_dong = 0,
                ngay_cap_nhat = SYSUTCDATETIME()
            WHERE id_faq = @id;
            """;

        return ExecuteAsync(sql, cancellationToken, CreateParameter("@id", id));
    }

    private Task<IReadOnlyList<FaqDto>> GetFaqsInternalAsync(
        string? moduleCode,
        int? categoryId,
        string? query,
        bool includeInactive,
        CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_faq, id_danh_muc_faq, cau_hoi, cau_tra_loi, ma_phan_he, pham_vi_hien_thi, thu_tu_sap_xep
            FROM dbo.cau_hoi_thuong_gap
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

        if (categoryId.HasValue)
        {
            sql += " AND id_danh_muc_faq = @categoryId";
            parameters.Add(CreateParameter("@categoryId", categoryId.Value));
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            sql += " AND (cau_hoi LIKE @query OR cau_tra_loi LIKE @query)";
            parameters.Add(CreateParameter("@query", $"%{query.Trim()}%"));
        }

        sql += " ORDER BY thu_tu_sap_xep, id_faq;";
        return QueryAsync(sql, ReadFaq, cancellationToken, parameters);
    }

    public async Task<ProcedureCategoryDto?> GetProcedureCategoryByIdAsync(int id, bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_danh_muc_thu_tuc, ten_danh_muc, mo_ta, thu_tu_sap_xep
            FROM dbo.danh_muc_thu_tuc
            WHERE id_danh_muc_thu_tuc = @id
            """;

        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }

        sql += ";";
        var items = await QueryAsync(sql, ReadProcedureCategory, cancellationToken, new[] { CreateParameter("@id", id) });
        return items.FirstOrDefault();
    }

    public async Task<ProcedureCategoryDto?> CreateProcedureCategoryAsync(UpsertProcedureCategoryRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.danh_muc_thu_tuc (
                ten_danh_muc,
                mo_ta,
                thu_tu_sap_xep,
                id_nguoi_tao_tu_auth)
            OUTPUT INSERTED.id_danh_muc_thu_tuc
            VALUES (@name, @description, @sortOrder, @creator);
            """;

        var id = (int)await InsertAsync(sql, cancellationToken,
            CreateParameter("@name", TrimOrOriginal(request.Name)),
            CreateParameter("@description", TrimToNull(request.Description)),
            CreateParameter("@sortOrder", request.SortOrder),
            CreateParameter("@creator", request.CreatorIdFromAuth));

        return await GetProcedureCategoryByIdAsync(id, true, cancellationToken);
    }

    public async Task<ProcedureCategoryDto?> UpdateProcedureCategoryAsync(int id, UpsertProcedureCategoryRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.danh_muc_thu_tuc
            SET ten_danh_muc = @name,
                mo_ta = @description,
                thu_tu_sap_xep = @sortOrder,
                dang_hoat_dong = 1
            WHERE id_danh_muc_thu_tuc = @id;
            """;

        var affected = await ExecuteAsync(sql, cancellationToken,
            CreateParameter("@id", id),
            CreateParameter("@name", TrimOrOriginal(request.Name)),
            CreateParameter("@description", TrimToNull(request.Description)),
            CreateParameter("@sortOrder", request.SortOrder));

        return affected == 0 ? null : await GetProcedureCategoryByIdAsync(id, true, cancellationToken);
    }

    public Task<int> DeleteProcedureCategoryAsync(int id, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.danh_muc_thu_tuc
            SET dang_hoat_dong = 0
            WHERE id_danh_muc_thu_tuc = @id;
            """;

        return ExecuteAsync(sql, cancellationToken, CreateParameter("@id", id));
    }

    public Task<IReadOnlyList<ProcedureDto>> GetAdminProceduresAsync(int? categoryId, string? query, CancellationToken cancellationToken)
    {
        return GetProceduresInternalAsync(categoryId, query, true, cancellationToken);
    }

    public async Task<ProcedureDto?> GetProcedureByIdAsync(long id, bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT
                id_thu_tuc,
                id_danh_muc_thu_tuc,
                ma_thu_tuc,
                ten_thu_tuc,
                mo_ta_ngan,
                cac_buoc_chi_tiet,
                ho_so_can_chuan_bi,
                id_don_vi_xu_ly,
                dia_diem_thuc_hien,
                duong_dan_truc_tuyen,
                pham_vi_hien_thi
            FROM dbo.thu_tuc
            WHERE id_thu_tuc = @id
            """;

        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }

        sql += ";";
        var items = await QueryAsync(sql, ReadProcedure, cancellationToken, new[] { CreateParameter("@id", id) });
        return items.FirstOrDefault();
    }

    public async Task<ProcedureDto?> CreateProcedureAsync(UpsertProcedureRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.thu_tuc (
                id_danh_muc_thu_tuc,
                ma_thu_tuc,
                ten_thu_tuc,
                mo_ta_ngan,
                cac_buoc_chi_tiet,
                ho_so_can_chuan_bi,
                id_don_vi_xu_ly,
                dia_diem_thuc_hien,
                duong_dan_truc_tuyen,
                pham_vi_hien_thi,
                id_nguoi_tao_tu_auth,
                id_nguoi_duyet_tu_auth)
            OUTPUT INSERTED.id_thu_tuc
            VALUES (
                @categoryId,
                @code,
                @name,
                @shortDescription,
                @detailSteps,
                @requiredDocuments,
                @handlingUnitId,
                @location,
                @onlineUrl,
                @visibility,
                @creator,
                @approver);
            """;

        var id = await InsertAsync(sql, cancellationToken,
            CreateParameter("@categoryId", request.CategoryId),
            CreateParameter("@code", TrimToNull(request.Code)),
            CreateParameter("@name", TrimOrOriginal(request.Name)),
            CreateParameter("@shortDescription", TrimToNull(request.ShortDescription)),
            CreateParameter("@detailSteps", request.DetailSteps),
            CreateParameter("@requiredDocuments", request.RequiredDocuments),
            CreateParameter("@handlingUnitId", request.HandlingUnitId),
            CreateParameter("@location", TrimToNull(request.Location)),
            CreateParameter("@onlineUrl", TrimToNull(request.OnlineUrl)),
            CreateParameter("@visibility", NormalizeVisibility(request.Visibility)),
            CreateParameter("@creator", request.CreatorIdFromAuth),
            CreateParameter("@approver", request.ApproverIdFromAuth));

        return await GetProcedureByIdAsync(id, true, cancellationToken);
    }

    public async Task<ProcedureDto?> UpdateProcedureAsync(long id, UpsertProcedureRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.thu_tuc
            SET id_danh_muc_thu_tuc = @categoryId,
                ma_thu_tuc = @code,
                ten_thu_tuc = @name,
                mo_ta_ngan = @shortDescription,
                cac_buoc_chi_tiet = @detailSteps,
                ho_so_can_chuan_bi = @requiredDocuments,
                id_don_vi_xu_ly = @handlingUnitId,
                dia_diem_thuc_hien = @location,
                duong_dan_truc_tuyen = @onlineUrl,
                pham_vi_hien_thi = @visibility,
                dang_hoat_dong = 1,
                id_nguoi_duyet_tu_auth = @approver,
                ngay_cap_nhat = SYSUTCDATETIME()
            WHERE id_thu_tuc = @id;
            """;

        var affected = await ExecuteAsync(sql, cancellationToken,
            CreateParameter("@id", id),
            CreateParameter("@categoryId", request.CategoryId),
            CreateParameter("@code", TrimToNull(request.Code)),
            CreateParameter("@name", TrimOrOriginal(request.Name)),
            CreateParameter("@shortDescription", TrimToNull(request.ShortDescription)),
            CreateParameter("@detailSteps", request.DetailSteps),
            CreateParameter("@requiredDocuments", request.RequiredDocuments),
            CreateParameter("@handlingUnitId", request.HandlingUnitId),
            CreateParameter("@location", TrimToNull(request.Location)),
            CreateParameter("@onlineUrl", TrimToNull(request.OnlineUrl)),
            CreateParameter("@visibility", NormalizeVisibility(request.Visibility)),
            CreateParameter("@approver", request.ApproverIdFromAuth));

        return affected == 0 ? null : await GetProcedureByIdAsync(id, true, cancellationToken);
    }

    public Task<int> DeleteProcedureAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.thu_tuc
            SET dang_hoat_dong = 0,
                ngay_cap_nhat = SYSUTCDATETIME()
            WHERE id_thu_tuc = @id;
            """;

        return ExecuteAsync(sql, cancellationToken, CreateParameter("@id", id));
    }

    private Task<IReadOnlyList<ProcedureDto>> GetProceduresInternalAsync(
        int? categoryId,
        string? query,
        bool includeInactive,
        CancellationToken cancellationToken)
    {
        var sql = """
            SELECT
                id_thu_tuc,
                id_danh_muc_thu_tuc,
                ma_thu_tuc,
                ten_thu_tuc,
                mo_ta_ngan,
                cac_buoc_chi_tiet,
                ho_so_can_chuan_bi,
                id_don_vi_xu_ly,
                dia_diem_thuc_hien,
                duong_dan_truc_tuyen,
                pham_vi_hien_thi
            FROM dbo.thu_tuc
            WHERE 1 = 1
            """;

        var parameters = new List<DbParameter>();
        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }

        if (categoryId.HasValue)
        {
            sql += " AND id_danh_muc_thu_tuc = @categoryId";
            parameters.Add(CreateParameter("@categoryId", categoryId.Value));
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            sql += " AND (ten_thu_tuc LIKE @query OR mo_ta_ngan LIKE @query OR ma_thu_tuc LIKE @query)";
            parameters.Add(CreateParameter("@query", $"%{query.Trim()}%"));
        }

        sql += " ORDER BY ten_thu_tuc;";
        return QueryAsync(sql, ReadProcedure, cancellationToken, parameters);
    }
}
