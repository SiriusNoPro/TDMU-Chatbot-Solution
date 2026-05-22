using System.Data.Common;
using schedule_service.Models;

namespace schedule_service.Services;

public partial class ScheduleRepository
{
    public async Task<ScheduleStatsDto> GetStatsAsync(CancellationToken cancellationToken)
    {
        var conflicts = await GetConflictsAsync(null, cancellationToken);

        const string sql = """
            SELECT
                (SELECT COUNT(1) FROM dbo.hoc_ky),
                (SELECT COUNT(1) FROM dbo.hoc_ky WHERE la_hoc_ky_hien_tai = 1),
                (SELECT COUNT(1) FROM dbo.mon_hoc WHERE dang_hoat_dong = 1),
                (SELECT COUNT(1) FROM dbo.lop_hoc_phan WHERE dang_hoat_dong = 1),
                (SELECT COUNT(1) FROM dbo.lich_hoc WHERE dang_hoat_dong = 1),
                (SELECT COUNT(DISTINCT id_phong_tu_map)
                 FROM dbo.lich_hoc
                 WHERE dang_hoat_dong = 1
                   AND (ngay_hoc = CAST(SYSUTCDATETIME() AS DATE)
                        OR (ngay_hoc IS NULL
                            AND (ngay_bat_dau IS NULL OR ngay_bat_dau <= CAST(SYSUTCDATETIME() AS DATE))
                            AND (ngay_ket_thuc IS NULL OR ngay_ket_thuc >= CAST(SYSUTCDATETIME() AS DATE))
                            AND thu_trong_tuan = DATEPART(WEEKDAY, CAST(SYSUTCDATETIME() AS DATE))))),
                (SELECT COUNT(1)
                 FROM dbo.lich_hoc
                 WHERE dang_hoat_dong = 1
                   AND (ngay_hoc IS NULL OR thu_trong_tuan IS NULL)
                   AND (ngay_hoc IS NULL AND (ngay_bat_dau IS NULL OR ngay_ket_thuc IS NULL)));
            """;

        var stats = await QueryAsync(sql, reader => new ScheduleStatsDto(
            GetInt32FromAggregate(reader, 0),
            GetInt32FromAggregate(reader, 1),
            GetInt32FromAggregate(reader, 2),
            GetInt32FromAggregate(reader, 3),
            GetInt32FromAggregate(reader, 4),
            GetInt32FromAggregate(reader, 5),
            conflicts.Count,
            GetInt32FromAggregate(reader, 6)), cancellationToken);

        return stats.FirstOrDefault() ?? new ScheduleStatsDto(0, 0, 0, 0, 0, 0, conflicts.Count, 0);
    }

    public async Task<IReadOnlyList<RoomStatusDto>> GetRoomStatusesAsync(DateOnly? date, TimeOnly? at, CancellationToken cancellationToken)
    {
        var targetDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var targetTime = at ?? TimeOnly.FromDateTime(DateTime.UtcNow);
        var entries = await GetScheduleEntriesAsync(null, null, null, null, targetDate, ToScheduleDayOfWeek(targetDate), cancellationToken);

        return entries
            .GroupBy(entry => entry.RoomIdFromMap)
            .Select(group =>
            {
                var current = group.FirstOrDefault(entry => entry.StartTime <= targetTime && entry.EndTime > targetTime);
                var conflicts = group
                    .SelectMany((left, i) => group.Skip(i + 1).Select(right => new { left, right }))
                    .Any(pair => TimesOverlap(pair.left.StartTime, pair.left.EndTime, pair.right.StartTime, pair.right.EndTime));

                var status = conflicts ? "CONFLICT" : current != null ? "BUSY" : "EMPTY";
                return new RoomStatusDto(group.Key, targetDate, status, group.Count(), current);
            })
            .OrderBy(status => status.RoomIdFromMap)
            .ToList();
    }

    public async Task<IReadOnlyList<ScheduleConflictDto>> GetConflictsAsync(DateOnly? date, CancellationToken cancellationToken)
    {
        var sql = """
            SELECT
                CASE
                    WHEN a.id_phong_tu_map = b.id_phong_tu_map THEN N'ROOM'
                    ELSE N'LECTURER'
                END,
                a.id_lich_hoc,
                b.id_lich_hoc,
                a.id_phong_tu_map,
                sa.id_giang_vien_tu_auth,
                COALESCE(a.ngay_hoc, b.ngay_hoc),
                COALESCE(a.thu_trong_tuan, b.thu_trong_tuan),
                a.gio_bat_dau,
                a.gio_ket_thuc,
                b.gio_bat_dau,
                b.gio_ket_thuc,
                sa.ma_lop_hoc_phan,
                sb.ma_lop_hoc_phan,
                ca.ten_mon_hoc,
                cb.ten_mon_hoc
            FROM dbo.lich_hoc a
            INNER JOIN dbo.lich_hoc b ON a.id_lich_hoc < b.id_lich_hoc
            INNER JOIN dbo.lop_hoc_phan sa ON sa.id_lop_hoc_phan = a.id_lop_hoc_phan
            INNER JOIN dbo.lop_hoc_phan sb ON sb.id_lop_hoc_phan = b.id_lop_hoc_phan
            INNER JOIN dbo.mon_hoc ca ON ca.id_mon_hoc = sa.id_mon_hoc
            INNER JOIN dbo.mon_hoc cb ON cb.id_mon_hoc = sb.id_mon_hoc
            WHERE a.dang_hoat_dong = 1
              AND b.dang_hoat_dong = 1
              AND sa.dang_hoat_dong = 1
              AND sb.dang_hoat_dong = 1
              AND ca.dang_hoat_dong = 1
              AND cb.dang_hoat_dong = 1
              AND (a.id_phong_tu_map = b.id_phong_tu_map
                   OR (sa.id_giang_vien_tu_auth IS NOT NULL AND sa.id_giang_vien_tu_auth = sb.id_giang_vien_tu_auth))
              AND a.gio_bat_dau < b.gio_ket_thuc
              AND b.gio_bat_dau < a.gio_ket_thuc
              AND (
                    (a.ngay_hoc IS NOT NULL AND b.ngay_hoc IS NOT NULL AND a.ngay_hoc = b.ngay_hoc)
                    OR (a.ngay_hoc IS NULL AND b.ngay_hoc IS NULL AND a.thu_trong_tuan = b.thu_trong_tuan
                        AND (a.ngay_bat_dau IS NULL OR b.ngay_ket_thuc IS NULL OR a.ngay_bat_dau <= b.ngay_ket_thuc)
                        AND (b.ngay_bat_dau IS NULL OR a.ngay_ket_thuc IS NULL OR b.ngay_bat_dau <= a.ngay_ket_thuc))
                  )
            """;

        var parameters = new List<DbParameter>();
        if (date.HasValue)
        {
            sql += """

                 AND (
                    a.ngay_hoc = @date
                    OR (a.ngay_hoc IS NULL AND (a.ngay_bat_dau IS NULL OR a.ngay_bat_dau <= @date) AND (a.ngay_ket_thuc IS NULL OR a.ngay_ket_thuc >= @date))
                 )
                 AND (
                    b.ngay_hoc = @date
                    OR (b.ngay_hoc IS NULL AND (b.ngay_bat_dau IS NULL OR b.ngay_bat_dau <= @date) AND (b.ngay_ket_thuc IS NULL OR b.ngay_ket_thuc >= @date))
                 )
                 AND (a.ngay_hoc IS NOT NULL OR a.thu_trong_tuan = @dayOfWeek)
                 AND (b.ngay_hoc IS NOT NULL OR b.thu_trong_tuan = @dayOfWeek)
                """;
            parameters.Add(CreateParameter("@date", ToDateTime(date.Value)));
            parameters.Add(CreateParameter("@dayOfWeek", ToScheduleDayOfWeek(date.Value)));
        }

        sql += " ORDER BY a.id_phong_tu_map, a.gio_bat_dau, a.id_lich_hoc;";
        return await QueryAsync(sql, ReadConflict, cancellationToken, parameters);
    }

    private static bool TimesOverlap(TimeOnly leftStart, TimeOnly leftEnd, TimeOnly rightStart, TimeOnly rightEnd)
    {
        return leftStart < rightEnd && rightStart < leftEnd;
    }

    private static byte ToScheduleDayOfWeek(DateOnly date)
    {
        return date.DayOfWeek == DayOfWeek.Sunday ? (byte)7 : (byte)date.DayOfWeek;
    }

    private static ScheduleConflictDto ReadConflict(DbDataReader reader)
    {
        return new ScheduleConflictDto(
            reader.GetString(0),
            reader.GetInt64(1),
            reader.GetInt64(2),
            reader.GetInt64(3),
            GetNullableInt64(reader, 4),
            GetNullableDateOnly(reader, 5),
            GetNullableByte(reader, 6),
            GetTimeOnly(reader, 7),
            GetTimeOnly(reader, 8),
            GetTimeOnly(reader, 9),
            GetTimeOnly(reader, 10),
            reader.GetString(11),
            reader.GetString(12),
            reader.GetString(13),
            reader.GetString(14));
    }

    private static int GetInt32FromAggregate(DbDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? 0 : Convert.ToInt32(reader.GetValue(ordinal));
    }
}
