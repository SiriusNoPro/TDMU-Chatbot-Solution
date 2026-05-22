using content_service.Models;

namespace content_service.Services;

public partial class ContentRepository
{
    public async Task<AdmissionChecklistDto?> GetAdmissionChecklistByIdAsync(long id, bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_danh_sach_nhap_hoc, ten_danh_sach_nhap_hoc, nam_khoa_tuyen, doi_tuong_ap_dung, mo_ta
            FROM dbo.danh_sach_nhap_hoc
            WHERE id_danh_sach_nhap_hoc = @id
            """;

        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }

        sql += ";";
        var items = await QueryAsync(sql, ReadAdmissionChecklist, cancellationToken, new[] { CreateParameter("@id", id) });
        return items.FirstOrDefault();
    }

    public async Task<AdmissionChecklistDto?> CreateAdmissionChecklistAsync(UpsertAdmissionChecklistRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.danh_sach_nhap_hoc (
                ten_danh_sach_nhap_hoc,
                nam_khoa_tuyen,
                doi_tuong_ap_dung,
                mo_ta,
                id_nguoi_tao_tu_auth)
            OUTPUT INSERTED.id_danh_sach_nhap_hoc
            VALUES (@name, @year, @audience, @description, @creator);
            """;

        var id = await InsertAsync(sql, cancellationToken,
            CreateParameter("@name", TrimOrOriginal(request.Name)),
            CreateParameter("@year", TrimToNull(request.Year)),
            CreateParameter("@audience", TrimToNull(request.Audience)),
            CreateParameter("@description", TrimToNull(request.Description)),
            CreateParameter("@creator", request.CreatorIdFromAuth));

        return await GetAdmissionChecklistByIdAsync(id, true, cancellationToken);
    }

    public async Task<AdmissionChecklistDto?> UpdateAdmissionChecklistAsync(long id, UpsertAdmissionChecklistRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.danh_sach_nhap_hoc
            SET ten_danh_sach_nhap_hoc = @name,
                nam_khoa_tuyen = @year,
                doi_tuong_ap_dung = @audience,
                mo_ta = @description,
                dang_hoat_dong = 1,
                ngay_cap_nhat = SYSUTCDATETIME()
            WHERE id_danh_sach_nhap_hoc = @id;
            """;

        var affected = await ExecuteAsync(sql, cancellationToken,
            CreateParameter("@id", id),
            CreateParameter("@name", TrimOrOriginal(request.Name)),
            CreateParameter("@year", TrimToNull(request.Year)),
            CreateParameter("@audience", TrimToNull(request.Audience)),
            CreateParameter("@description", TrimToNull(request.Description)));

        return affected == 0 ? null : await GetAdmissionChecklistByIdAsync(id, true, cancellationToken);
    }

    public Task<int> DeleteAdmissionChecklistAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.danh_sach_nhap_hoc
            SET dang_hoat_dong = 0,
                ngay_cap_nhat = SYSUTCDATETIME()
            WHERE id_danh_sach_nhap_hoc = @id;
            """;

        return ExecuteAsync(sql, cancellationToken, CreateParameter("@id", id));
    }

    public async Task<AdmissionStepDto?> GetAdmissionStepByIdAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id_buoc_nhap_hoc, id_danh_sach_nhap_hoc, ten_buoc, mo_ta_buoc, ho_so_can_chuan_bi,
                   thong_tin_dia_diem, id_don_vi_phuc_vu, thu_tu_sap_xep, bat_buoc
            FROM dbo.cac_buoc_nhap_hoc
            WHERE id_buoc_nhap_hoc = @id;
            """;

        var items = await QueryAsync(sql, ReadAdmissionStep, cancellationToken, new[] { CreateParameter("@id", id) });
        return items.FirstOrDefault();
    }

    public async Task<AdmissionStepDto?> CreateAdmissionStepAsync(UpsertAdmissionStepRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.cac_buoc_nhap_hoc (
                id_danh_sach_nhap_hoc,
                ten_buoc,
                mo_ta_buoc,
                ho_so_can_chuan_bi,
                thong_tin_dia_diem,
                id_don_vi_phuc_vu,
                thu_tu_sap_xep,
                bat_buoc,
                id_nguoi_tao_tu_auth)
            OUTPUT INSERTED.id_buoc_nhap_hoc
            VALUES (
                @checklistId,
                @name,
                @description,
                @requiredDocuments,
                @location,
                @unitId,
                @sortOrder,
                @required,
                @creator);
            """;

        var id = await InsertAsync(sql, cancellationToken,
            CreateParameter("@checklistId", request.ChecklistId),
            CreateParameter("@name", TrimOrOriginal(request.Name)),
            CreateParameter("@description", request.Description),
            CreateParameter("@requiredDocuments", request.RequiredDocuments),
            CreateParameter("@location", TrimToNull(request.Location)),
            CreateParameter("@unitId", request.UnitId),
            CreateParameter("@sortOrder", request.SortOrder),
            CreateParameter("@required", request.Required),
            CreateParameter("@creator", request.CreatorIdFromAuth));

        return await GetAdmissionStepByIdAsync(id, cancellationToken);
    }

    public async Task<AdmissionStepDto?> UpdateAdmissionStepAsync(long id, UpsertAdmissionStepRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.cac_buoc_nhap_hoc
            SET id_danh_sach_nhap_hoc = @checklistId,
                ten_buoc = @name,
                mo_ta_buoc = @description,
                ho_so_can_chuan_bi = @requiredDocuments,
                thong_tin_dia_diem = @location,
                id_don_vi_phuc_vu = @unitId,
                thu_tu_sap_xep = @sortOrder,
                bat_buoc = @required
            WHERE id_buoc_nhap_hoc = @id;
            """;

        var affected = await ExecuteAsync(sql, cancellationToken,
            CreateParameter("@id", id),
            CreateParameter("@checklistId", request.ChecklistId),
            CreateParameter("@name", TrimOrOriginal(request.Name)),
            CreateParameter("@description", request.Description),
            CreateParameter("@requiredDocuments", request.RequiredDocuments),
            CreateParameter("@location", TrimToNull(request.Location)),
            CreateParameter("@unitId", request.UnitId),
            CreateParameter("@sortOrder", request.SortOrder),
            CreateParameter("@required", request.Required));

        return affected == 0 ? null : await GetAdmissionStepByIdAsync(id, cancellationToken);
    }

    public Task<int> DeleteAdmissionStepAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = """
            DELETE FROM dbo.cac_buoc_nhap_hoc
            WHERE id_buoc_nhap_hoc = @id;
            """;

        return ExecuteAsync(sql, cancellationToken, CreateParameter("@id", id));
    }
}
