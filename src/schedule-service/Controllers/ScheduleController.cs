using Microsoft.AspNetCore.Mvc;
using schedule_service.Models;
using schedule_service.Services;

namespace schedule_service.Controllers;

[ApiController]
[Route("api/schedule")]
public class ScheduleController : ControllerBase
{
    private readonly ScheduleRepository _repository;

    public ScheduleController(ScheduleRepository repository)
    {
        _repository = repository;
    }

    [HttpGet("health")]
    public async Task<IActionResult> Health(CancellationToken cancellationToken)
    {
        var connected = await _repository.CanConnectAsync(cancellationToken);
        return Ok(new { service = "schedule-service", database = "tdmu_schedule_db", connected });
    }

    [HttpGet("semesters")]
    public async Task<IActionResult> GetSemesters(CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetSemestersAsync(cancellationToken));
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetStatsAsync(cancellationToken));
    }

    [HttpGet("semesters/{semesterId:long}")]
    public async Task<IActionResult> GetSemester(long semesterId, CancellationToken cancellationToken)
    {
        var semester = await _repository.GetSemesterByIdAsync(semesterId, cancellationToken);
        return semester == null ? NotFound() : Ok(semester);
    }

    [HttpPost("semesters")]
    public async Task<IActionResult> CreateSemester([FromBody] UpsertSemesterRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return StatusCode(StatusCodes.Status201Created, await _repository.CreateSemesterAsync(request, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("semesters/{semesterId:long}")]
    public async Task<IActionResult> UpdateSemester(long semesterId, [FromBody] UpsertSemesterRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var semester = await _repository.UpdateSemesterAsync(semesterId, request, cancellationToken);
            return semester == null ? NotFound() : Ok(semester);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("semesters/{semesterId:long}")]
    public async Task<IActionResult> DeleteSemester(long semesterId, CancellationToken cancellationToken)
    {
        return await _repository.DeleteSemesterAsync(semesterId, cancellationToken) == 0 ? NotFound() : NoContent();
    }

    [HttpGet("courses")]
    public async Task<IActionResult> GetCourses([FromQuery] string? query, CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetCoursesAsync(query, cancellationToken));
    }

    [HttpGet("courses/{courseId:long}")]
    public async Task<IActionResult> GetCourse(long courseId, [FromQuery] bool includeInactive, CancellationToken cancellationToken)
    {
        var course = await _repository.GetCourseByIdAsync(courseId, includeInactive, cancellationToken);
        return course == null ? NotFound() : Ok(course);
    }

    [HttpPost("courses")]
    public async Task<IActionResult> CreateCourse([FromBody] UpsertCourseRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return StatusCode(StatusCodes.Status201Created, await _repository.CreateCourseAsync(request, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("courses/{courseId:long}")]
    public async Task<IActionResult> UpdateCourse(long courseId, [FromBody] UpsertCourseRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var course = await _repository.UpdateCourseAsync(courseId, request, cancellationToken);
            return course == null ? NotFound() : Ok(course);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("courses/{courseId:long}")]
    public async Task<IActionResult> DeleteCourse(long courseId, CancellationToken cancellationToken)
    {
        return await _repository.DeleteCourseAsync(courseId, cancellationToken) == 0 ? NotFound() : NoContent();
    }

    [HttpGet("class-sections")]
    public async Task<IActionResult> GetClassSections(
        [FromQuery] long? semesterId,
        [FromQuery] long? courseId,
        [FromQuery] long? lecturerId,
        CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetClassSectionsAsync(semesterId, courseId, lecturerId, cancellationToken));
    }

    [HttpGet("class-sections/{classSectionId:long}")]
    public async Task<IActionResult> GetClassSection(long classSectionId, [FromQuery] bool includeInactive, CancellationToken cancellationToken)
    {
        var section = await _repository.GetClassSectionByIdAsync(classSectionId, includeInactive, cancellationToken);
        return section == null ? NotFound() : Ok(section);
    }

    [HttpPost("class-sections")]
    public async Task<IActionResult> CreateClassSection([FromBody] UpsertClassSectionRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return StatusCode(StatusCodes.Status201Created, await _repository.CreateClassSectionAsync(request, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("class-sections/{classSectionId:long}")]
    public async Task<IActionResult> UpdateClassSection(long classSectionId, [FromBody] UpsertClassSectionRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var section = await _repository.UpdateClassSectionAsync(classSectionId, request, cancellationToken);
            return section == null ? NotFound() : Ok(section);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("class-sections/{classSectionId:long}")]
    public async Task<IActionResult> DeleteClassSection(long classSectionId, CancellationToken cancellationToken)
    {
        return await _repository.DeleteClassSectionAsync(classSectionId, cancellationToken) == 0 ? NotFound() : NoContent();
    }

    [HttpGet("entries")]
    public async Task<IActionResult> GetScheduleEntries(
        [FromQuery] long? semesterId,
        [FromQuery] long? classSectionId,
        [FromQuery] long? roomId,
        [FromQuery] long? lecturerId,
        [FromQuery] DateOnly? date,
        [FromQuery] byte? dayOfWeek,
        CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetScheduleEntriesAsync(
            semesterId,
            classSectionId,
            roomId,
            lecturerId,
            date,
            dayOfWeek,
            cancellationToken));
    }

    [HttpGet("entries/{entryId:long}")]
    public async Task<IActionResult> GetScheduleEntry(long entryId, [FromQuery] bool includeInactive, CancellationToken cancellationToken)
    {
        var entry = await _repository.GetScheduleEntryByIdAsync(entryId, includeInactive, cancellationToken);
        return entry == null ? NotFound() : Ok(entry);
    }

    [HttpPost("entries")]
    public async Task<IActionResult> CreateScheduleEntry([FromBody] UpsertScheduleEntryRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return StatusCode(StatusCodes.Status201Created, await _repository.CreateScheduleEntryAsync(request, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("entries/{entryId:long}")]
    public async Task<IActionResult> UpdateScheduleEntry(long entryId, [FromBody] UpsertScheduleEntryRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var entry = await _repository.UpdateScheduleEntryAsync(entryId, request, cancellationToken);
            return entry == null ? NotFound() : Ok(entry);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("entries/{entryId:long}")]
    public async Task<IActionResult> DeleteScheduleEntry(long entryId, CancellationToken cancellationToken)
    {
        return await _repository.DeleteScheduleEntryAsync(entryId, cancellationToken) == 0 ? NotFound() : NoContent();
    }

    [HttpGet("room-statuses")]
    public async Task<IActionResult> GetRoomStatuses(
        [FromQuery] DateOnly? date,
        [FromQuery] TimeOnly? at,
        CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetRoomStatusesAsync(date, at, cancellationToken));
    }

    [HttpGet("conflicts")]
    public async Task<IActionResult> GetConflicts([FromQuery] DateOnly? date, CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetConflictsAsync(date, cancellationToken));
    }

    // ADMIN ENDPOINTS

    /// <summary>
    /// Admin: Lấy danh sách lớp học phần (quản trị)
    /// </summary>
    [HttpGet("admin/class-sections")]
    public async Task<IActionResult> AdminGetClassSections([FromQuery] long? semesterId = null, CancellationToken cancellationToken = default)
    {
        var sections = await _repository.GetClassSectionsAsync(semesterId, null, null, cancellationToken);
        return Ok(sections ?? Array.Empty<ClassSectionDto>());
    }

    /// <summary>
    /// Admin: Tạo lớp học phần mới
    /// </summary>
    [HttpPost("admin/class-sections")]
    public async Task<IActionResult> AdminCreateClassSection([FromBody] UpsertClassSectionRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var section = await _repository.CreateClassSectionAsync(request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, section);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Admin: Cập nhật lớp học phần
    /// </summary>
    [HttpPut("admin/class-sections/{classSectionId:long}")]
    public async Task<IActionResult> AdminUpdateClassSection(long classSectionId, [FromBody] UpsertClassSectionRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var section = await _repository.UpdateClassSectionAsync(classSectionId, request, cancellationToken);
            return section == null ? NotFound() : Ok(section);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Admin: Xóa lớp học phần
    /// </summary>
    [HttpDelete("admin/class-sections/{classSectionId:long}")]
    public async Task<IActionResult> AdminDeleteClassSection(long classSectionId, CancellationToken cancellationToken)
    {
        return await _repository.DeleteClassSectionAsync(classSectionId, cancellationToken) == 0 ? NotFound() : NoContent();
    }

    /// <summary>
    /// Admin: Lấy danh sách lịch học (quản trị)
    /// </summary>
    [HttpGet("admin/entries")]
    public async Task<IActionResult> AdminGetScheduleEntries([FromQuery] long? semesterId = null, [FromQuery] long? classSectionId = null, CancellationToken cancellationToken = default)
    {
        var entries = await _repository.GetScheduleEntriesAsync(semesterId, classSectionId, null, null, null, null, cancellationToken);
        return Ok(entries ?? Array.Empty<ScheduleEntryDto>());
    }

    /// <summary>
    /// Admin: Tạo lịch học mới
    /// </summary>
    [HttpPost("admin/entries")]
    public async Task<IActionResult> AdminCreateScheduleEntry([FromBody] UpsertScheduleEntryRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var entry = await _repository.CreateScheduleEntryAsync(request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, entry);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Admin: Cập nhật lịch học
    /// </summary>
    [HttpPut("admin/entries/{entryId:long}")]
    public async Task<IActionResult> AdminUpdateScheduleEntry(long entryId, [FromBody] UpsertScheduleEntryRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var entry = await _repository.UpdateScheduleEntryAsync(entryId, request, cancellationToken);
            return entry == null ? NotFound() : Ok(entry);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Admin: Xóa lịch học
    /// </summary>
    [HttpDelete("admin/entries/{entryId:long}")]
    public async Task<IActionResult> AdminDeleteScheduleEntry(long entryId, CancellationToken cancellationToken)
    {
        return await _repository.DeleteScheduleEntryAsync(entryId, cancellationToken) == 0 ? NotFound() : NoContent();
    }

    /// <summary>
    /// Admin: Kiểm tra xung đột lịch
    /// </summary>
    [HttpGet("admin/conflicts-check")]
    public async Task<IActionResult> AdminCheckConflicts([FromQuery] DateOnly? date = null, CancellationToken cancellationToken = default)
    {
        var conflicts = await _repository.GetConflictsAsync(date, cancellationToken);
        return Ok(new { totalConflicts = conflicts?.Count() ?? 0, conflicts = conflicts ?? Array.Empty<ScheduleConflictDto>() });
    }
}
