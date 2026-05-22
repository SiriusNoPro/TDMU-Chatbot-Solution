using System.Data.Common;
using content_service.Models;

namespace content_service.Services;

public partial class ContentRepository
{
    public Task<IReadOnlyList<OrganizationDto>> GetAdminOrganizationsAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                id_don_vi,
                ma_don_vi,
                ten_don_vi,
                loai_don_vi,
                mo_ta,
                thong_tin_phong_lam_viec,
                so_dien_thoai,
                dia_chi_email,
                duong_dan_website,
                gio_hoat_dong
            FROM dbo.don_vi_to_chuc
            ORDER BY hien_thi_cong_khai DESC, loai_don_vi, ten_don_vi;
            """;

        return QueryAsync(sql, ReadOrganization, cancellationToken);
    }

    public async Task<OrganizationDto?> GetOrganizationByIdAsync(long id, bool includeHidden, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT
                id_don_vi,
                ma_don_vi,
                ten_don_vi,
                loai_don_vi,
                mo_ta,
                thong_tin_phong_lam_viec,
                so_dien_thoai,
                dia_chi_email,
                duong_dan_website,
                gio_hoat_dong
            FROM dbo.don_vi_to_chuc
            WHERE id_don_vi = @id
            """;

        if (!includeHidden)
        {
            sql += " AND hien_thi_cong_khai = 1";
        }

        sql += ";";
        var items = await QueryAsync(sql, ReadOrganization, cancellationToken, new[] { CreateParameter("@id", id) });
        return items.FirstOrDefault();
    }

    public async Task<OrganizationDto?> CreateOrganizationAsync(UpsertOrganizationRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.don_vi_to_chuc (
                ma_don_vi,
                ten_don_vi,
                loai_don_vi,
                mo_ta,
                thong_tin_phong_lam_viec,
                so_dien_thoai,
                dia_chi_email,
                duong_dan_website,
                gio_hoat_dong,
                hien_thi_cong_khai,
                id_nguoi_tao_tu_auth,
                id_nguoi_cap_nhat_tu_auth)
            OUTPUT INSERTED.id_don_vi
            VALUES (
                @code,
                @name,
                @type,
                @description,
                @office,
                @phone,
                @email,
                @website,
                @hours,
                @public,
                @creator,
                @updater);
            """;

        var id = await InsertAsync(sql, cancellationToken,
            CreateParameter("@code", TrimToNull(request.Code)),
            CreateParameter("@name", TrimOrOriginal(request.Name)),
            CreateParameter("@type", TrimOrOriginal(request.Type)),
            CreateParameter("@description", TrimToNull(request.Description)),
            CreateParameter("@office", TrimToNull(request.Office)),
            CreateParameter("@phone", TrimToNull(request.Phone)),
            CreateParameter("@email", TrimToNull(request.Email)),
            CreateParameter("@website", TrimToNull(request.Website)),
            CreateParameter("@hours", TrimToNull(request.Hours)),
            CreateParameter("@public", request.Public),
            CreateParameter("@creator", request.CreatorIdFromAuth),
            CreateParameter("@updater", request.UpdaterIdFromAuth));

        return await GetOrganizationByIdAsync(id, true, cancellationToken);
    }

    public async Task<OrganizationDto?> UpdateOrganizationAsync(long id, UpsertOrganizationRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.don_vi_to_chuc
            SET ma_don_vi = @code,
                ten_don_vi = @name,
                loai_don_vi = @type,
                mo_ta = @description,
                thong_tin_phong_lam_viec = @office,
                so_dien_thoai = @phone,
                dia_chi_email = @email,
                duong_dan_website = @website,
                gio_hoat_dong = @hours,
                hien_thi_cong_khai = @public,
                id_nguoi_cap_nhat_tu_auth = @updater,
                ngay_cap_nhat = SYSUTCDATETIME()
            WHERE id_don_vi = @id;
            """;

        var affected = await ExecuteAsync(sql, cancellationToken,
            CreateParameter("@id", id),
            CreateParameter("@code", TrimToNull(request.Code)),
            CreateParameter("@name", TrimOrOriginal(request.Name)),
            CreateParameter("@type", TrimOrOriginal(request.Type)),
            CreateParameter("@description", TrimToNull(request.Description)),
            CreateParameter("@office", TrimToNull(request.Office)),
            CreateParameter("@phone", TrimToNull(request.Phone)),
            CreateParameter("@email", TrimToNull(request.Email)),
            CreateParameter("@website", TrimToNull(request.Website)),
            CreateParameter("@hours", TrimToNull(request.Hours)),
            CreateParameter("@public", request.Public),
            CreateParameter("@updater", request.UpdaterIdFromAuth ?? request.CreatorIdFromAuth));

        return affected == 0 ? null : await GetOrganizationByIdAsync(id, true, cancellationToken);
    }

    public Task<int> HideOrganizationAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.don_vi_to_chuc
            SET hien_thi_cong_khai = 0,
                ngay_cap_nhat = SYSUTCDATETIME()
            WHERE id_don_vi = @id;
            """;

        return ExecuteAsync(sql, cancellationToken, CreateParameter("@id", id));
    }

    public Task<IReadOnlyList<ContentPageDto>> GetAdminPagesAsync(string? group, string? status, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT
                id_trang,
                duong_dan_tinh,
                tieu_de,
                tom_tat,
                noi_dung_markdown,
                nhom_noi_dung,
                pham_vi_hien_thi,
                trang_thai_xuat_ban,
                xuat_ban_tu,
                xuat_ban_den
            FROM dbo.trang_noi_dung
            WHERE 1 = 1
            """;

        var parameters = new List<DbParameter>();
        if (!string.IsNullOrWhiteSpace(group))
        {
            sql += " AND nhom_noi_dung = @group";
            parameters.Add(CreateParameter("@group", group.Trim()));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            sql += " AND trang_thai_xuat_ban = @status";
            parameters.Add(CreateParameter("@status", status.Trim().ToUpperInvariant()));
        }

        sql += " ORDER BY ngay_tao DESC, id_trang DESC;";
        return QueryAsync(sql, ReadContentPage, cancellationToken, parameters);
    }

    public async Task<ContentPageDto?> GetPageByIdAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                id_trang,
                duong_dan_tinh,
                tieu_de,
                tom_tat,
                noi_dung_markdown,
                nhom_noi_dung,
                pham_vi_hien_thi,
                trang_thai_xuat_ban,
                xuat_ban_tu,
                xuat_ban_den
            FROM dbo.trang_noi_dung
            WHERE id_trang = @id;
            """;

        var pages = await QueryAsync(sql, ReadContentPage, cancellationToken, new[] { CreateParameter("@id", id) });
        return pages.FirstOrDefault();
    }

    public async Task<ContentPageDto?> CreateContentPageAsync(UpsertContentPageRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.trang_noi_dung (
                duong_dan_tinh,
                tieu_de,
                tom_tat,
                noi_dung_markdown,
                nhom_noi_dung,
                pham_vi_hien_thi,
                trang_thai_xuat_ban,
                xuat_ban_tu,
                xuat_ban_den,
                id_nguoi_tao_tu_auth,
                id_nguoi_duyet_tu_auth)
            OUTPUT INSERTED.id_trang
            VALUES (
                @slug,
                @title,
                @summary,
                @markdown,
                @group,
                @visibility,
                @status,
                @publishFrom,
                @publishTo,
                @creator,
                @approver);
            """;

        var id = await InsertAsync(sql, cancellationToken,
            CreateParameter("@slug", TrimOrOriginal(request.Slug)),
            CreateParameter("@title", TrimOrOriginal(request.Title)),
            CreateParameter("@summary", TrimToNull(request.Summary)),
            CreateParameter("@markdown", request.Markdown),
            CreateParameter("@group", TrimOrOriginal(request.Group)),
            CreateParameter("@visibility", NormalizeVisibility(request.Visibility)),
            CreateParameter("@status", NormalizePageStatus(request.Status)),
            CreateParameter("@publishFrom", request.PublishFrom),
            CreateParameter("@publishTo", request.PublishTo),
            CreateParameter("@creator", request.CreatorIdFromAuth),
            CreateParameter("@approver", request.ApproverIdFromAuth));

        return await GetPageByIdAsync(id, cancellationToken);
    }

    public async Task<ContentPageDto?> UpdateContentPageAsync(long id, UpsertContentPageRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.trang_noi_dung
            SET duong_dan_tinh = @slug,
                tieu_de = @title,
                tom_tat = @summary,
                noi_dung_markdown = @markdown,
                nhom_noi_dung = @group,
                pham_vi_hien_thi = @visibility,
                trang_thai_xuat_ban = @status,
                xuat_ban_tu = @publishFrom,
                xuat_ban_den = @publishTo,
                id_nguoi_duyet_tu_auth = @approver,
                ngay_cap_nhat = SYSUTCDATETIME()
            WHERE id_trang = @id;
            """;

        var affected = await ExecuteAsync(sql, cancellationToken,
            CreateParameter("@id", id),
            CreateParameter("@slug", TrimOrOriginal(request.Slug)),
            CreateParameter("@title", TrimOrOriginal(request.Title)),
            CreateParameter("@summary", TrimToNull(request.Summary)),
            CreateParameter("@markdown", request.Markdown),
            CreateParameter("@group", TrimOrOriginal(request.Group)),
            CreateParameter("@visibility", NormalizeVisibility(request.Visibility)),
            CreateParameter("@status", NormalizePageStatus(request.Status)),
            CreateParameter("@publishFrom", request.PublishFrom),
            CreateParameter("@publishTo", request.PublishTo),
            CreateParameter("@approver", request.ApproverIdFromAuth));

        return affected == 0 ? null : await GetPageByIdAsync(id, cancellationToken);
    }

    public Task<int> ArchiveContentPageAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.trang_noi_dung
            SET trang_thai_xuat_ban = N'ARCHIVED',
                ngay_cap_nhat = SYSUTCDATETIME()
            WHERE id_trang = @id;
            """;

        return ExecuteAsync(sql, cancellationToken, CreateParameter("@id", id));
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

    private static string TrimOrOriginal(string value)
    {
        var trimmed = value.Trim();
        return trimmed.Length == 0 ? value : trimmed;
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string NormalizeVisibility(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "PUBLIC" : value.Trim().ToUpperInvariant();
    }

    private static string NormalizePageStatus(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "DRAFT" : value.Trim().ToUpperInvariant();
    }
}
