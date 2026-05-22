using System.Data.Common;
using content_service.Models;
using Microsoft.Data.SqlClient;

namespace content_service.Services;

public partial class ContentRepository
{
    private readonly DatabaseOptions _options;

    public ContentRepository(DatabaseOptions options)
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

    public Task<IReadOnlyList<OrganizationDto>> GetOrganizationsAsync(CancellationToken cancellationToken)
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
            WHERE hien_thi_cong_khai = 1
            ORDER BY loai_don_vi, ten_don_vi;
            """;

        return QueryAsync(sql, ReadOrganization, cancellationToken);
    }

    public async Task<ContentPageDto?> GetPageBySlugAsync(string slug, CancellationToken cancellationToken)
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
            WHERE duong_dan_tinh = @slug
              AND trang_thai_xuat_ban = N'PUBLISHED'
              AND (xuat_ban_tu IS NULL OR xuat_ban_tu <= SYSUTCDATETIME())
              AND (xuat_ban_den IS NULL OR xuat_ban_den >= SYSUTCDATETIME());
            """;

        var parameters = new[] { CreateParameter("@slug", slug) };
        var pages = await QueryAsync(sql, ReadContentPage, cancellationToken, parameters);
        return pages.FirstOrDefault();
    }

    public Task<IReadOnlyList<ContentPageDto>> GetPagesAsync(string? group, CancellationToken cancellationToken)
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
            WHERE trang_thai_xuat_ban = N'PUBLISHED'
              AND (xuat_ban_tu IS NULL OR xuat_ban_tu <= SYSUTCDATETIME())
              AND (xuat_ban_den IS NULL OR xuat_ban_den >= SYSUTCDATETIME())
            """;

        var parameters = new List<DbParameter>();
        if (!string.IsNullOrWhiteSpace(group))
        {
            sql += " AND nhom_noi_dung = @group";
            parameters.Add(CreateParameter("@group", group.Trim()));
        }

        sql += " ORDER BY ngay_tao DESC, id_trang DESC;";
        return QueryAsync(sql, ReadContentPage, cancellationToken, parameters);
    }

    public Task<IReadOnlyList<FaqCategoryDto>> GetFaqCategoriesAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id_danh_muc_faq, ten_danh_muc, ma_phan_he, mo_ta, thu_tu_sap_xep
            FROM dbo.danh_muc_cau_hoi_thuong_gap
            WHERE dang_hoat_dong = 1
            ORDER BY thu_tu_sap_xep, ten_danh_muc;
            """;

        return QueryAsync(sql, ReadFaqCategory, cancellationToken);
    }

    public Task<IReadOnlyList<FaqDto>> GetFaqsAsync(string? moduleCode, int? categoryId, string? query, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_faq, id_danh_muc_faq, cau_hoi, cau_tra_loi, ma_phan_he, pham_vi_hien_thi, thu_tu_sap_xep
            FROM dbo.cau_hoi_thuong_gap
            WHERE dang_hoat_dong = 1
            """;

        var parameters = new List<DbParameter>();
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

    public Task<IReadOnlyList<ProcedureCategoryDto>> GetProcedureCategoriesAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id_danh_muc_thu_tuc, ten_danh_muc, mo_ta, thu_tu_sap_xep
            FROM dbo.danh_muc_thu_tuc
            WHERE dang_hoat_dong = 1
            ORDER BY thu_tu_sap_xep, ten_danh_muc;
            """;

        return QueryAsync(sql, ReadProcedureCategory, cancellationToken);
    }

    public Task<IReadOnlyList<ProcedureDto>> GetProceduresAsync(int? categoryId, string? query, CancellationToken cancellationToken)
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
            WHERE dang_hoat_dong = 1
            """;

        var parameters = new List<DbParameter>();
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

    public Task<IReadOnlyList<AdmissionChecklistDto>> GetAdmissionChecklistsAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id_danh_sach_nhap_hoc, ten_danh_sach_nhap_hoc, nam_khoa_tuyen, doi_tuong_ap_dung, mo_ta
            FROM dbo.danh_sach_nhap_hoc
            WHERE dang_hoat_dong = 1
            ORDER BY ngay_tao DESC, id_danh_sach_nhap_hoc DESC;
            """;

        return QueryAsync(sql, ReadAdmissionChecklist, cancellationToken);
    }

    public Task<IReadOnlyList<AdmissionStepDto>> GetAdmissionStepsAsync(long? checklistId, CancellationToken cancellationToken)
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

        sql += " ORDER BY id_danh_sach_nhap_hoc, thu_tu_sap_xep, id_buoc_nhap_hoc;";
        return QueryAsync(sql, ReadAdmissionStep, cancellationToken, parameters);
    }

    public Task<IReadOnlyList<AdmissionScheduleDto>> GetAdmissionSchedulesAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id_lich_nhap_hoc, tieu_de, thoi_gian_bat_dau, thoi_gian_ket_thuc, thong_tin_dia_diem, ghi_chu
            FROM dbo.lich_nhap_hoc
            WHERE dang_hoat_dong = 1
            ORDER BY thoi_gian_bat_dau, id_lich_nhap_hoc;
            """;

        return QueryAsync(sql, ReadAdmissionSchedule, cancellationToken);
    }

    public Task<IReadOnlyList<TuitionPolicyDto>> GetTuitionPoliciesAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id_chinh_sach_hoc_phi, tieu_de_chinh_sach, nam_khoa_tuyen, ten_chuong_trinh,
                   noi_dung_muc_phi, han_thanh_toan, ghi_chu
            FROM dbo.chinh_sach_hoc_phi
            WHERE dang_hoat_dong = 1
            ORDER BY han_thanh_toan, id_chinh_sach_hoc_phi;
            """;

        return QueryAsync(sql, ReadTuitionPolicy, cancellationToken);
    }

    public Task<IReadOnlyList<PaymentMethodDto>> GetPaymentMethodsAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id_phuong_thuc_thanh_toan, ten_phuong_thuc, ten_don_vi_cung_cap, huong_dan, duong_dan_ho_tro
            FROM dbo.phuong_thuc_thanh_toan
            WHERE dang_hoat_dong = 1
            ORDER BY ten_phuong_thuc;
            """;

        return QueryAsync(sql, ReadPaymentMethod, cancellationToken);
    }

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
            throw new InvalidOperationException("Content database is disabled.");
        }

        if (string.IsNullOrWhiteSpace(_options.ConnectionString))
        {
            throw new InvalidOperationException("Content database connection string is missing.");
        }

        if (!string.Equals(_options.Provider, "sqlserver", StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("content-service currently supports sqlserver provider.");
        }

        var connection = new SqlConnection(_options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private static DbParameter CreateParameter(string name, object? value)
    {
        return new SqlParameter(name, value ?? DBNull.Value);
    }

    private static OrganizationDto ReadOrganization(DbDataReader reader)
    {
        return new OrganizationDto(
            reader.GetInt64(0),
            GetNullableString(reader, 1),
            reader.GetString(2),
            reader.GetString(3),
            GetNullableString(reader, 4),
            GetNullableString(reader, 5),
            GetNullableString(reader, 6),
            GetNullableString(reader, 7),
            GetNullableString(reader, 8),
            GetNullableString(reader, 9));
    }

    private static ContentPageDto ReadContentPage(DbDataReader reader)
    {
        return new ContentPageDto(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.GetString(2),
            GetNullableString(reader, 3),
            GetNullableString(reader, 4),
            reader.GetString(5),
            reader.GetString(6),
            reader.GetString(7),
            GetNullableDateTime(reader, 8),
            GetNullableDateTime(reader, 9));
    }

    private static FaqCategoryDto ReadFaqCategory(DbDataReader reader)
    {
        return new FaqCategoryDto(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetString(2),
            GetNullableString(reader, 3),
            reader.GetInt32(4));
    }

    private static FaqDto ReadFaq(DbDataReader reader)
    {
        return new FaqDto(
            reader.GetInt64(0),
            GetNullableInt32(reader, 1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            reader.GetString(5),
            reader.GetInt32(6));
    }

    private static ProcedureCategoryDto ReadProcedureCategory(DbDataReader reader)
    {
        return new ProcedureCategoryDto(
            reader.GetInt32(0),
            reader.GetString(1),
            GetNullableString(reader, 2),
            reader.GetInt32(3));
    }

    private static ProcedureDto ReadProcedure(DbDataReader reader)
    {
        return new ProcedureDto(
            reader.GetInt64(0),
            GetNullableInt32(reader, 1),
            GetNullableString(reader, 2),
            reader.GetString(3),
            GetNullableString(reader, 4),
            GetNullableString(reader, 5),
            GetNullableString(reader, 6),
            GetNullableInt64(reader, 7),
            GetNullableString(reader, 8),
            GetNullableString(reader, 9),
            reader.GetString(10));
    }

    private static AdmissionChecklistDto ReadAdmissionChecklist(DbDataReader reader)
    {
        return new AdmissionChecklistDto(
            reader.GetInt64(0),
            reader.GetString(1),
            GetNullableString(reader, 2),
            GetNullableString(reader, 3),
            GetNullableString(reader, 4));
    }

    private static AdmissionStepDto ReadAdmissionStep(DbDataReader reader)
    {
        return new AdmissionStepDto(
            reader.GetInt64(0),
            reader.GetInt64(1),
            reader.GetString(2),
            GetNullableString(reader, 3),
            GetNullableString(reader, 4),
            GetNullableString(reader, 5),
            GetNullableInt64(reader, 6),
            reader.GetInt32(7),
            reader.GetBoolean(8));
    }

    private static AdmissionScheduleDto ReadAdmissionSchedule(DbDataReader reader)
    {
        return new AdmissionScheduleDto(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.GetDateTime(2),
            GetNullableDateTime(reader, 3),
            GetNullableString(reader, 4),
            GetNullableString(reader, 5));
    }

    private static TuitionPolicyDto ReadTuitionPolicy(DbDataReader reader)
    {
        return new TuitionPolicyDto(
            reader.GetInt64(0),
            reader.GetString(1),
            GetNullableString(reader, 2),
            GetNullableString(reader, 3),
            GetNullableString(reader, 4),
            GetNullableDateTime(reader, 5),
            GetNullableString(reader, 6));
    }

    private static PaymentMethodDto ReadPaymentMethod(DbDataReader reader)
    {
        return new PaymentMethodDto(
            reader.GetInt64(0),
            reader.GetString(1),
            GetNullableString(reader, 2),
            GetNullableString(reader, 3),
            GetNullableString(reader, 4));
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

    private static DateTime? GetNullableDateTime(DbDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetDateTime(ordinal);
    }
}
