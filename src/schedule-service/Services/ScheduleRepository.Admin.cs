using System.Data.Common;
using schedule_service.Models;

namespace schedule_service.Services;

public partial class ScheduleRepository
{
    public async Task<SemesterDto?> GetSemesterByIdAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id_hoc_ky, ma_hoc_ky, ten_hoc_ky, ngay_bat_dau, ngay_ket_thuc, la_hoc_ky_hien_tai
            FROM dbo.hoc_ky
            WHERE id_hoc_ky = @id;
            """;

        var items = await QueryAsync(sql, ReadSemester, cancellationToken, new[] { CreateParameter("@id", id) });
        return items.FirstOrDefault();
    }

    public async Task<SemesterDto?> CreateSemesterAsync(UpsertSemesterRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.Code, "code");
        ValidateRequired(request.Name, "name");
        ValidateDateRange(request.StartDate, request.EndDate);

        if (request.IsCurrent)
        {
            await ExecuteAsync("UPDATE dbo.hoc_ky SET la_hoc_ky_hien_tai = 0;", cancellationToken);
        }

        const string sql = """
            INSERT INTO dbo.hoc_ky (ma_hoc_ky, ten_hoc_ky, ngay_bat_dau, ngay_ket_thuc, la_hoc_ky_hien_tai, id_nguoi_tao_tu_auth)
            OUTPUT INSERTED.id_hoc_ky
            VALUES (@code, @name, @startDate, @endDate, @isCurrent, @creator);
            """;

        var id = await InsertAsync(sql, cancellationToken,
            CreateParameter("@code", request.Code.Trim()),
            CreateParameter("@name", request.Name.Trim()),
            CreateParameter("@startDate", ToDateTime(request.StartDate)),
            CreateParameter("@endDate", ToDateTime(request.EndDate)),
            CreateParameter("@isCurrent", request.IsCurrent),
            CreateParameter("@creator", request.CreatorIdFromAuth));

        return await GetSemesterByIdAsync(id, cancellationToken);
    }

    public async Task<SemesterDto?> UpdateSemesterAsync(long id, UpsertSemesterRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.Code, "code");
        ValidateRequired(request.Name, "name");
        ValidateDateRange(request.StartDate, request.EndDate);

        if (request.IsCurrent)
        {
            await ExecuteAsync("UPDATE dbo.hoc_ky SET la_hoc_ky_hien_tai = 0 WHERE id_hoc_ky <> @id;", cancellationToken, CreateParameter("@id", id));
        }

        const string sql = """
            UPDATE dbo.hoc_ky
            SET ma_hoc_ky = @code,
                ten_hoc_ky = @name,
                ngay_bat_dau = @startDate,
                ngay_ket_thuc = @endDate,
                la_hoc_ky_hien_tai = @isCurrent
            WHERE id_hoc_ky = @id;
            """;

        var affected = await ExecuteAsync(sql, cancellationToken,
            CreateParameter("@id", id),
            CreateParameter("@code", request.Code.Trim()),
            CreateParameter("@name", request.Name.Trim()),
            CreateParameter("@startDate", ToDateTime(request.StartDate)),
            CreateParameter("@endDate", ToDateTime(request.EndDate)),
            CreateParameter("@isCurrent", request.IsCurrent));

        return affected == 0 ? null : await GetSemesterByIdAsync(id, cancellationToken);
    }

    public Task<int> DeleteSemesterAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = "DELETE FROM dbo.hoc_ky WHERE id_hoc_ky = @id;";
        return ExecuteAsync(sql, cancellationToken, CreateParameter("@id", id));
    }

    public async Task<CourseDto?> GetCourseByIdAsync(long id, bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT id_mon_hoc, ma_mon_hoc, ten_mon_hoc, so_tin_chi, id_don_vi_quan_ly_tu_content
            FROM dbo.mon_hoc
            WHERE id_mon_hoc = @id
            """;

        if (!includeInactive)
        {
            sql += " AND dang_hoat_dong = 1";
        }

        sql += ";";
        var items = await QueryAsync(sql, ReadCourse, cancellationToken, new[] { CreateParameter("@id", id) });
        return items.FirstOrDefault();
    }

    public async Task<CourseDto?> CreateCourseAsync(UpsertCourseRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.Code, "code");
        ValidateRequired(request.Name, "name");

        const string sql = """
            INSERT INTO dbo.mon_hoc (ma_mon_hoc, ten_mon_hoc, so_tin_chi, id_don_vi_quan_ly_tu_content, id_nguoi_tao_tu_auth, dang_hoat_dong)
            OUTPUT INSERTED.id_mon_hoc
            VALUES (@code, @name, @credits, @unitId, @creator, @active);
            """;

        var id = await InsertAsync(sql, cancellationToken,
            CreateParameter("@code", request.Code.Trim()),
            CreateParameter("@name", request.Name.Trim()),
            CreateParameter("@credits", request.Credits),
            CreateParameter("@unitId", request.ManagingUnitIdFromContent),
            CreateParameter("@creator", request.CreatorIdFromAuth),
            CreateParameter("@active", request.Active));

        return await GetCourseByIdAsync(id, true, cancellationToken);
    }

    public async Task<CourseDto?> UpdateCourseAsync(long id, UpsertCourseRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.Code, "code");
        ValidateRequired(request.Name, "name");

        const string sql = """
            UPDATE dbo.mon_hoc
            SET ma_mon_hoc = @code,
                ten_mon_hoc = @name,
                so_tin_chi = @credits,
                id_don_vi_quan_ly_tu_content = @unitId,
                dang_hoat_dong = @active
            WHERE id_mon_hoc = @id;
            """;

        var affected = await ExecuteAsync(sql, cancellationToken,
            CreateParameter("@id", id),
            CreateParameter("@code", request.Code.Trim()),
            CreateParameter("@name", request.Name.Trim()),
            CreateParameter("@credits", request.Credits),
            CreateParameter("@unitId", request.ManagingUnitIdFromContent),
            CreateParameter("@active", request.Active));

        return affected == 0 ? null : await GetCourseByIdAsync(id, true, cancellationToken);
    }

    public Task<int> DeleteCourseAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = "UPDATE dbo.mon_hoc SET dang_hoat_dong = 0 WHERE id_mon_hoc = @id;";
        return ExecuteAsync(sql, cancellationToken, CreateParameter("@id", id));
    }

    public async Task<ClassSectionDto?> GetClassSectionByIdAsync(long id, bool includeInactive, CancellationToken cancellationToken)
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
            WHERE s.id_lop_hoc_phan = @id
            """;

        if (!includeInactive)
        {
            sql += " AND s.dang_hoat_dong = 1 AND c.dang_hoat_dong = 1";
        }

        sql += ";";
        var items = await QueryAsync(sql, ReadClassSection, cancellationToken, new[] { CreateParameter("@id", id) });
        return items.FirstOrDefault();
    }

    public async Task<ClassSectionDto?> CreateClassSectionAsync(UpsertClassSectionRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.SectionCode, "sectionCode");

        const string sql = """
            INSERT INTO dbo.lop_hoc_phan (
                id_mon_hoc,
                id_hoc_ky,
                ma_lop_hoc_phan,
                ma_lop,
                id_giang_vien_tu_auth,
                so_luong_sinh_vien_toi_da,
                id_nguoi_tao_tu_auth,
                dang_hoat_dong)
            OUTPUT INSERTED.id_lop_hoc_phan
            VALUES (@courseId, @semesterId, @sectionCode, @classCode, @lecturerId, @maxStudents, @creator, @active);
            """;

        var id = await InsertAsync(sql, cancellationToken,
            CreateParameter("@courseId", request.CourseId),
            CreateParameter("@semesterId", request.SemesterId),
            CreateParameter("@sectionCode", request.SectionCode.Trim()),
            CreateParameter("@classCode", TrimToNull(request.ClassCode)),
            CreateParameter("@lecturerId", request.LecturerIdFromAuth),
            CreateParameter("@maxStudents", request.MaxStudents),
            CreateParameter("@creator", request.CreatorIdFromAuth),
            CreateParameter("@active", request.Active));

        return await GetClassSectionByIdAsync(id, true, cancellationToken);
    }

    public async Task<ClassSectionDto?> UpdateClassSectionAsync(long id, UpsertClassSectionRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.SectionCode, "sectionCode");

        const string sql = """
            UPDATE dbo.lop_hoc_phan
            SET id_mon_hoc = @courseId,
                id_hoc_ky = @semesterId,
                ma_lop_hoc_phan = @sectionCode,
                ma_lop = @classCode,
                id_giang_vien_tu_auth = @lecturerId,
                so_luong_sinh_vien_toi_da = @maxStudents,
                dang_hoat_dong = @active
            WHERE id_lop_hoc_phan = @id;
            """;

        var affected = await ExecuteAsync(sql, cancellationToken,
            CreateParameter("@id", id),
            CreateParameter("@courseId", request.CourseId),
            CreateParameter("@semesterId", request.SemesterId),
            CreateParameter("@sectionCode", request.SectionCode.Trim()),
            CreateParameter("@classCode", TrimToNull(request.ClassCode)),
            CreateParameter("@lecturerId", request.LecturerIdFromAuth),
            CreateParameter("@maxStudents", request.MaxStudents),
            CreateParameter("@active", request.Active));

        return affected == 0 ? null : await GetClassSectionByIdAsync(id, true, cancellationToken);
    }

    public Task<int> DeleteClassSectionAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = "UPDATE dbo.lop_hoc_phan SET dang_hoat_dong = 0 WHERE id_lop_hoc_phan = @id;";
        return ExecuteAsync(sql, cancellationToken, CreateParameter("@id", id));
    }

    public async Task<ScheduleEntryDto?> GetScheduleEntryByIdAsync(long id, bool includeInactive, CancellationToken cancellationToken)
    {
        var sql = ScheduleSelectSql + " WHERE l.id_lich_hoc = @id";
        if (!includeInactive)
        {
            sql += " AND l.dang_hoat_dong = 1 AND s.dang_hoat_dong = 1 AND c.dang_hoat_dong = 1";
        }

        sql += ";";
        var items = await QueryAsync(sql, ReadScheduleEntry, cancellationToken, new[] { CreateParameter("@id", id) });
        return items.FirstOrDefault();
    }

    public async Task<ScheduleEntryDto?> CreateScheduleEntryAsync(UpsertScheduleEntryRequest request, CancellationToken cancellationToken)
    {
        ValidateScheduleRequest(request);

        const string sql = """
            INSERT INTO dbo.lich_hoc (
                id_lop_hoc_phan,
                id_phong_tu_map,
                ngay_hoc,
                thu_trong_tuan,
                gio_bat_dau,
                gio_ket_thuc,
                ngay_bat_dau,
                ngay_ket_thuc,
                ghi_chu,
                dang_hoat_dong,
                id_nguoi_tao_tu_auth)
            OUTPUT INSERTED.id_lich_hoc
            VALUES (@classSectionId, @roomId, @studyDate, @dayOfWeek, @startTime, @endTime, @startDate, @endDate, @note, @active, @creator);
            """;

        var id = await InsertAsync(sql, cancellationToken, ScheduleParameters(request));
        return await GetScheduleEntryByIdAsync(id, true, cancellationToken);
    }

    public async Task<ScheduleEntryDto?> UpdateScheduleEntryAsync(long id, UpsertScheduleEntryRequest request, CancellationToken cancellationToken)
    {
        ValidateScheduleRequest(request);

        const string sql = """
            UPDATE dbo.lich_hoc
            SET id_lop_hoc_phan = @classSectionId,
                id_phong_tu_map = @roomId,
                ngay_hoc = @studyDate,
                thu_trong_tuan = @dayOfWeek,
                gio_bat_dau = @startTime,
                gio_ket_thuc = @endTime,
                ngay_bat_dau = @startDate,
                ngay_ket_thuc = @endDate,
                ghi_chu = @note,
                dang_hoat_dong = @active
            WHERE id_lich_hoc = @id;
            """;

        var parameters = new List<DbParameter> { CreateParameter("@id", id) };
        parameters.AddRange(ScheduleParameters(request));

        var affected = await ExecuteAsync(sql, cancellationToken, parameters.ToArray());
        return affected == 0 ? null : await GetScheduleEntryByIdAsync(id, true, cancellationToken);
    }

    public Task<int> DeleteScheduleEntryAsync(long id, CancellationToken cancellationToken)
    {
        const string sql = "UPDATE dbo.lich_hoc SET dang_hoat_dong = 0 WHERE id_lich_hoc = @id;";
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

    private static DbParameter[] ScheduleParameters(UpsertScheduleEntryRequest request)
    {
        return new[]
        {
            CreateParameter("@classSectionId", request.ClassSectionId),
            CreateParameter("@roomId", request.RoomIdFromMap),
            CreateParameter("@studyDate", ToNullableDateTime(request.StudyDate)),
            CreateParameter("@dayOfWeek", request.DayOfWeek),
            CreateParameter("@startTime", request.StartTime.ToTimeSpan()),
            CreateParameter("@endTime", request.EndTime.ToTimeSpan()),
            CreateParameter("@startDate", ToNullableDateTime(request.StartDate)),
            CreateParameter("@endDate", ToNullableDateTime(request.EndDate)),
            CreateParameter("@note", TrimToNull(request.Note)),
            CreateParameter("@active", request.Active),
            CreateParameter("@creator", request.CreatorIdFromAuth)
        };
    }

    private static void ValidateScheduleRequest(UpsertScheduleEntryRequest request)
    {
        if (request.StartTime >= request.EndTime)
        {
            throw new ArgumentException("startTime must be before endTime.");
        }

        if (request.DayOfWeek.HasValue && (request.DayOfWeek.Value < 1 || request.DayOfWeek.Value > 7))
        {
            throw new ArgumentException("dayOfWeek must be between 1 and 7.");
        }

        if (request.StartDate.HasValue && request.EndDate.HasValue)
        {
            ValidateDateRange(request.StartDate.Value, request.EndDate.Value);
        }

        if (!request.StudyDate.HasValue && !request.DayOfWeek.HasValue)
        {
            throw new ArgumentException("studyDate or dayOfWeek is required.");
        }
    }

    private static void ValidateDateRange(DateOnly startDate, DateOnly endDate)
    {
        if (startDate > endDate)
        {
            throw new ArgumentException("startDate must be before or equal to endDate.");
        }
    }

    private static void ValidateRequired(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{fieldName} is required.");
        }
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static DateTime ToDateTime(DateOnly value)
    {
        return value.ToDateTime(TimeOnly.MinValue);
    }

    private static DateTime? ToNullableDateTime(DateOnly? value)
    {
        return value.HasValue ? value.Value.ToDateTime(TimeOnly.MinValue) : null;
    }
}
