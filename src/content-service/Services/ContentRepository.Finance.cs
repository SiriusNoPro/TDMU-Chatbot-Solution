using content_service.Models;

namespace content_service.Services;

public partial class ContentRepository
{
    public async Task<AdmissionScheduleDto?> GetAdmissionScheduleByIdAsync(long id, bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_lich_nhap_hoc, tieu_de, thoi_gian_bat_dau, thoi_gian_ket_thuc, thong_tin_dia_diem, ghi_chu
            FROM dbo.lich_nhap_hoc
            WHERE id_lich_nhap_hoc = @id
            """;

        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }

        sql += ";";
        var items = await QueryAsync(sql, ReadAdmissionSchedule, cancellationToken, new[] { CreateParameter("@id", id) });
        return items.FirstOrDefault();
    }

    public async Task<AdmissionScheduleDto?> CreateAdmissionScheduleAsync(UpsertAdmissionScheduleRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.lich_nhap_hoc (
                tieu_de,
                thoi_gian_bat_dau,
                thoi_gian_ket_thuc,
                thong_tin_dia_diem,
                ghi_chu,
                id_nguoi_tao_tu_auth)
            OUTPUT INSERTED.id_lich_nhap_hoc
            VALUES (@title, @startTime, @endTime, @location, @note, @creator);
            """;

        var id = await InsertAsync(sql, cancellationToken,
            CreateParameter("@title", TrimOrOriginal(request.Title)),
            CreateParameter("@startTime", request.StartTime),
            CreateParameter("@endTime", request.EndTime),
            CreateParameter("@location", TrimToNull(request.Location)),
            CreateParameter("@note", request.Note),
            CreateParameter("@creator", request.CreatorIdFromAuth));

        return await GetAdmissionScheduleByIdAsync(id, true, cancellationToken);
    }

    public async Task<AdmissionScheduleDto?> UpdateAdmissionScheduleAsync(long id, UpsertAdmissionScheduleRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.lich_nhap_hoc
            SET tieu_de = @title,
                thoi_gian_bat_dau = @startTime,
                thoi_gian_ket_thuc = @endTime,
                thong_tin_dia_diem = @location,
                ghi_chu = @note,
                dang_hoat_dong = 1
            WHERE id_lich_nhap_hoc = @id;
            """;

        var affected = await ExecuteAsync(sql, cancellationToken,
            CreateParameter("@id", id),
            CreateParameter("@title", TrimOrOriginal(request.Title)),
            CreateParameter("@startTime", request.StartTime),
            CreateParameter("@endTime", request.EndTime),
            CreateParameter("@location", TrimToNull(request.Location)),
            CreateParameter("@note", request.Note));

        return affected == 0 ? null : await GetAdmissionScheduleByIdAsync(id, true, cancellationToken);
    }

    public Task<int> DeleteAdmissionScheduleAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.lich_nhap_hoc
            SET dang_hoat_dong = 0
            WHERE id_lich_nhap_hoc = @id;
            """;

        return ExecuteAsync(sql, cancellationToken, CreateParameter("@id", id));
    }

    public async Task<TuitionPolicyDto?> GetTuitionPolicyByIdAsync(long id, bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_chinh_sach_hoc_phi, tieu_de_chinh_sach, nam_khoa_tuyen, ten_chuong_trinh,
                   noi_dung_muc_phi, han_thanh_toan, ghi_chu
            FROM dbo.chinh_sach_hoc_phi
            WHERE id_chinh_sach_hoc_phi = @id
            """;

        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }

        sql += ";";
        var items = await QueryAsync(sql, ReadTuitionPolicy, cancellationToken, new[] { CreateParameter("@id", id) });
        return items.FirstOrDefault();
    }

    public async Task<TuitionPolicyDto?> CreateTuitionPolicyAsync(UpsertTuitionPolicyRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.chinh_sach_hoc_phi (
                tieu_de_chinh_sach,
                nam_khoa_tuyen,
                ten_chuong_trinh,
                noi_dung_muc_phi,
                han_thanh_toan,
                ghi_chu,
                id_nguoi_tao_tu_auth)
            OUTPUT INSERTED.id_chinh_sach_hoc_phi
            VALUES (@title, @year, @programName, @feeContent, @paymentDeadline, @note, @creator);
            """;

        var id = await InsertAsync(sql, cancellationToken,
            CreateParameter("@title", TrimOrOriginal(request.Title)),
            CreateParameter("@year", TrimToNull(request.Year)),
            CreateParameter("@programName", TrimToNull(request.ProgramName)),
            CreateParameter("@feeContent", TrimToNull(request.FeeContent)),
            CreateParameter("@paymentDeadline", request.PaymentDeadline),
            CreateParameter("@note", request.Note),
            CreateParameter("@creator", request.CreatorIdFromAuth));

        return await GetTuitionPolicyByIdAsync(id, true, cancellationToken);
    }

    public async Task<TuitionPolicyDto?> UpdateTuitionPolicyAsync(long id, UpsertTuitionPolicyRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.chinh_sach_hoc_phi
            SET tieu_de_chinh_sach = @title,
                nam_khoa_tuyen = @year,
                ten_chuong_trinh = @programName,
                noi_dung_muc_phi = @feeContent,
                han_thanh_toan = @paymentDeadline,
                ghi_chu = @note,
                dang_hoat_dong = 1
            WHERE id_chinh_sach_hoc_phi = @id;
            """;

        var affected = await ExecuteAsync(sql, cancellationToken,
            CreateParameter("@id", id),
            CreateParameter("@title", TrimOrOriginal(request.Title)),
            CreateParameter("@year", TrimToNull(request.Year)),
            CreateParameter("@programName", TrimToNull(request.ProgramName)),
            CreateParameter("@feeContent", TrimToNull(request.FeeContent)),
            CreateParameter("@paymentDeadline", request.PaymentDeadline),
            CreateParameter("@note", request.Note));

        return affected == 0 ? null : await GetTuitionPolicyByIdAsync(id, true, cancellationToken);
    }

    public Task<int> DeleteTuitionPolicyAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.chinh_sach_hoc_phi
            SET dang_hoat_dong = 0
            WHERE id_chinh_sach_hoc_phi = @id;
            """;

        return ExecuteAsync(sql, cancellationToken, CreateParameter("@id", id));
    }

    public async Task<PaymentMethodDto?> GetPaymentMethodByIdAsync(long id, bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_phuong_thuc_thanh_toan, ten_phuong_thuc, ten_don_vi_cung_cap, huong_dan, duong_dan_ho_tro
            FROM dbo.phuong_thuc_thanh_toan
            WHERE id_phuong_thuc_thanh_toan = @id
            """;

        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }

        sql += ";";
        var items = await QueryAsync(sql, ReadPaymentMethod, cancellationToken, new[] { CreateParameter("@id", id) });
        return items.FirstOrDefault();
    }

    public async Task<PaymentMethodDto?> CreatePaymentMethodAsync(UpsertPaymentMethodRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.phuong_thuc_thanh_toan (
                ten_phuong_thuc,
                ten_don_vi_cung_cap,
                huong_dan,
                duong_dan_ho_tro,
                id_nguoi_tao_tu_auth)
            OUTPUT INSERTED.id_phuong_thuc_thanh_toan
            VALUES (@name, @provider, @instruction, @supportUrl, @creator);
            """;

        var id = await InsertAsync(sql, cancellationToken,
            CreateParameter("@name", TrimOrOriginal(request.Name)),
            CreateParameter("@provider", TrimToNull(request.Provider)),
            CreateParameter("@instruction", request.Instruction),
            CreateParameter("@supportUrl", TrimToNull(request.SupportUrl)),
            CreateParameter("@creator", request.CreatorIdFromAuth));

        return await GetPaymentMethodByIdAsync(id, true, cancellationToken);
    }

    public async Task<PaymentMethodDto?> UpdatePaymentMethodAsync(long id, UpsertPaymentMethodRequest request, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.phuong_thuc_thanh_toan
            SET ten_phuong_thuc = @name,
                ten_don_vi_cung_cap = @provider,
                huong_dan = @instruction,
                duong_dan_ho_tro = @supportUrl,
                dang_hoat_dong = 1
            WHERE id_phuong_thuc_thanh_toan = @id;
            """;

        var affected = await ExecuteAsync(sql, cancellationToken,
            CreateParameter("@id", id),
            CreateParameter("@name", TrimOrOriginal(request.Name)),
            CreateParameter("@provider", TrimToNull(request.Provider)),
            CreateParameter("@instruction", request.Instruction),
            CreateParameter("@supportUrl", TrimToNull(request.SupportUrl)));

        return affected == 0 ? null : await GetPaymentMethodByIdAsync(id, true, cancellationToken);
    }

    public Task<int> DeletePaymentMethodAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.phuong_thuc_thanh_toan
            SET dang_hoat_dong = 0
            WHERE id_phuong_thuc_thanh_toan = @id;
            """;

        return ExecuteAsync(sql, cancellationToken, CreateParameter("@id", id));
    }
}
