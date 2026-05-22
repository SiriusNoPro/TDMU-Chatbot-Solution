namespace schedule_service.Models;

public record SemesterDto(
    long Id,
    string Code,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    bool IsCurrent);

public record CourseDto(
    long Id,
    string Code,
    string Name,
    int? Credits,
    long? ManagingUnitIdFromContent);

public record ClassSectionDto(
    long Id,
    long CourseId,
    long SemesterId,
    string SectionCode,
    string? ClassCode,
    long? LecturerIdFromAuth,
    int? MaxStudents,
    string CourseCode,
    string CourseName,
    string SemesterCode,
    string SemesterName);

public record ScheduleEntryDto(
    long Id,
    long ClassSectionId,
    long RoomIdFromMap,
    DateOnly? StudyDate,
    byte? DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    DateOnly? StartDate,
    DateOnly? EndDate,
    string? Note,
    string SectionCode,
    string? ClassCode,
    long CourseId,
    string CourseCode,
    string CourseName,
    long SemesterId,
    string SemesterCode,
    string SemesterName,
    long? LecturerIdFromAuth);

public record UpsertSemesterRequest(
    string Code,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    bool IsCurrent,
    long? CreatorIdFromAuth);

public record UpsertCourseRequest(
    string Code,
    string Name,
    int? Credits,
    long? ManagingUnitIdFromContent,
    long? CreatorIdFromAuth,
    bool Active);

public record UpsertClassSectionRequest(
    long CourseId,
    long SemesterId,
    string SectionCode,
    string? ClassCode,
    long? LecturerIdFromAuth,
    int? MaxStudents,
    long? CreatorIdFromAuth,
    bool Active);

public record UpsertScheduleEntryRequest(
    long ClassSectionId,
    long RoomIdFromMap,
    DateOnly? StudyDate,
    byte? DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    DateOnly? StartDate,
    DateOnly? EndDate,
    string? Note,
    long? CreatorIdFromAuth,
    bool Active);

public record ScheduleStatsDto(
    int TotalSemesters,
    int CurrentSemesters,
    int TotalCourses,
    int TotalClassSections,
    int ActiveScheduleEntries,
    int RoomsScheduledToday,
    int Conflicts,
    int EntriesToReview);

public record RoomStatusDto(
    long RoomIdFromMap,
    DateOnly Date,
    string Status,
    int EntryCount,
    ScheduleEntryDto? CurrentEntry);

public record ScheduleConflictDto(
    string ConflictType,
    long FirstEntryId,
    long SecondEntryId,
    long RoomIdFromMap,
    long? LecturerIdFromAuth,
    DateOnly? StudyDate,
    byte? DayOfWeek,
    TimeOnly FirstStartTime,
    TimeOnly FirstEndTime,
    TimeOnly SecondStartTime,
    TimeOnly SecondEndTime,
    string FirstSectionCode,
    string SecondSectionCode,
    string FirstCourseName,
    string SecondCourseName);
