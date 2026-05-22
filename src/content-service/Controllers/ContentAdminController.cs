using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using content_service.Models;
using content_service.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace content_service.Controllers;

[ApiController]
[Authorize(Policy = "ContentAdmin")]
[Route("api/content/admin")]
public class ContentAdminController : ControllerBase
{
    private readonly ContentRepository _repository;
    private readonly CloudinaryUploadService _cloudinaryUploadService;

    public ContentAdminController(ContentRepository repository, CloudinaryUploadService cloudinaryUploadService)
    {
        _repository = repository;
        _cloudinaryUploadService = cloudinaryUploadService;
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(CancellationToken cancellationToken)
        => Ok(await _repository.GetContentStatsAsync(cancellationToken));

    [HttpGet("audit-logs")]
    public async Task<IActionResult> GetAuditLogs([FromQuery] string? entityType, [FromQuery] long? entityId, [FromQuery] int take = 100, CancellationToken cancellationToken = default)
        => Ok(await _repository.GetAuditLogsAsync(entityType, entityId, take, cancellationToken));

    [HttpGet("versions")]
    public async Task<IActionResult> GetVersions([FromQuery] string entityType, [FromQuery] long entityId, CancellationToken cancellationToken)
        => Ok(await _repository.GetVersionsAsync(entityType, entityId, cancellationToken));

    [HttpGet("versions/{versionId:long}")]
    public async Task<IActionResult> GetVersion(long versionId, CancellationToken cancellationToken)
    {
        var item = await _repository.GetVersionByIdAsync(versionId, cancellationToken);
        return item == null ? NotFound() : Ok(item);
    }

    [HttpGet("uploads")]
    public async Task<IActionResult> GetUploads([FromQuery] string? entityType, [FromQuery] long? entityId, [FromQuery] bool includeInactive = false, CancellationToken cancellationToken = default)
        => Ok(await _repository.GetMediaAssetsAsync(entityType, entityId, includeInactive, cancellationToken));

    [HttpPost("uploads")]
    [RequestSizeLimit(50_000_000)]
    public async Task<IActionResult> UploadFile(
        [FromForm] IFormFile file,
        [FromForm] string entityType,
        [FromForm] long? entityId,
        [FromForm] string? category,
        [FromForm] string? folder,
        [FromForm] string? displayName,
        CancellationToken cancellationToken)
    {
        if (file == null)
        {
            return BadRequest(new { error = "file is required" });
        }

        if (string.IsNullOrWhiteSpace(entityType))
        {
            return BadRequest(new { error = "entityType is required" });
        }

        var upload = await _cloudinaryUploadService.UploadAsync(file, folder, cancellationToken);
        var media = await _repository.CreateMediaAssetAsync(
            entityType,
            entityId,
            category,
            string.IsNullOrWhiteSpace(displayName) ? file.FileName : displayName.Trim(),
            file.FileName,
            file.ContentType,
            file.Length,
            upload.PublicId,
            upload.Folder,
            upload.SecureUrl,
            upload.Url,
            upload.ResourceType,
            upload.RawResponseJson,
            GetActorUserId(),
            cancellationToken);

        await _repository.WriteAuditLogAsync(entityType, entityId, "UPLOAD_FILE", $"Uploaded file {file.FileName}", null, media, GetActorUserId(), GetActorName(), GetIpAddress(), GetUserAgent(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, media);
    }

    [HttpDelete("uploads/{id:long}")]
    public async Task<IActionResult> DeleteUpload(long id, CancellationToken cancellationToken)
    {
        var existing = await _repository.GetMediaAssetByIdAsync(id, cancellationToken);
        if (existing == null)
        {
            return NotFound();
        }

        string? warning = null;
        var cloudinaryDeleted = false;
        if (existing.Active)
        {
            try
            {
                var destroy = await _cloudinaryUploadService.DestroyAsync(existing.PublicId, existing.ResourceType ?? "raw", cancellationToken);
                cloudinaryDeleted = string.Equals(destroy.Result, "ok", StringComparison.OrdinalIgnoreCase) || string.Equals(destroy.Result, "not found", StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                warning = ex.Message;
            }
        }

        await _repository.DeactivateMediaAssetAsync(id, cancellationToken);
        var after = await _repository.GetMediaAssetByIdAsync(id, cancellationToken);
        await _repository.WriteAuditLogAsync(existing.EntityType, existing.EntityId, "DELETE_FILE", $"Deleted media asset {existing.DisplayName}", existing, after, GetActorUserId(), GetActorName(), GetIpAddress(), GetUserAgent(), cancellationToken);

        return Ok(new { success = true, cloudinaryDeleted, warning });
    }

    [HttpGet("organizations")]
    public async Task<IActionResult> GetOrganizations(CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetAdminOrganizationsAsync(cancellationToken));
    }

    [HttpGet("organizations/{id:long}")]
    public async Task<IActionResult> GetOrganization(long id, CancellationToken cancellationToken)
    {
        var item = await _repository.GetOrganizationByIdAsync(id, true, cancellationToken);
        return item == null ? NotFound() : Ok(item);
    }

    [HttpPost("organizations")]
    public async Task<IActionResult> CreateOrganization(UpsertOrganizationRequest request, CancellationToken cancellationToken)
    {
        var stamped = Stamp(request);
        var created = await _repository.CreateOrganizationAsync(stamped, cancellationToken);
        await RecordChangeAsync("ORGANIZATION", created.Id, "CREATE", null, created, $"Created organization {created.Name}", cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("organizations/{id:long}")]
    public async Task<IActionResult> UpdateOrganization(long id, UpsertOrganizationRequest request, CancellationToken cancellationToken)
    {
        var before = await _repository.GetOrganizationByIdAsync(id, true, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var updated = await _repository.UpdateOrganizationAsync(id, Stamp(request), cancellationToken);
        if (updated == null)
        {
            return NotFound();
        }

        await RecordChangeAsync("ORGANIZATION", id, "UPDATE", before, updated, $"Updated organization {updated.Name}", cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("organizations/{id:long}")]
    public async Task<IActionResult> DeleteOrganization(long id, CancellationToken cancellationToken)
    {
        var before = await _repository.GetOrganizationByIdAsync(id, true, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var affected = await _repository.HideOrganizationAsync(id, cancellationToken);
        if (affected == 0)
        {
            return NotFound();
        }

        var after = await _repository.GetOrganizationByIdAsync(id, true, cancellationToken);
        await RecordChangeAsync("ORGANIZATION", id, "DELETE", before, after, $"Hid organization {before.Name}", cancellationToken);
        return NoContent();
    }

    [HttpGet("pages")]
    public async Task<IActionResult> GetPages([FromQuery] string? group, [FromQuery] string? status, CancellationToken cancellationToken)
        => Ok(await _repository.GetAdminPagesAsync(group, status, cancellationToken));

    [HttpGet("pages/{id:long}")]
    public async Task<IActionResult> GetPage(long id, CancellationToken cancellationToken)
    {
        var item = await _repository.GetPageByIdAsync(id, cancellationToken);
        return item == null ? NotFound() : Ok(item);
    }

    [HttpPost("pages")]
    public async Task<IActionResult> CreatePage(UpsertContentPageRequest request, CancellationToken cancellationToken)
    {
        var created = await _repository.CreateContentPageAsync(Stamp(request), cancellationToken);
        if (created == null)
        {
            return BadRequest(new { error = "unable to create page" });
        }

        await RecordChangeAsync("PAGE", created.Id, "CREATE", null, created, $"Created page {created.Slug}", cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("pages/{id:long}")]
    public async Task<IActionResult> UpdatePage(long id, UpsertContentPageRequest request, CancellationToken cancellationToken)
    {
        var before = await _repository.GetPageByIdAsync(id, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var updated = await _repository.UpdateContentPageAsync(id, Stamp(request), cancellationToken);
        if (updated == null)
        {
            return NotFound();
        }

        await RecordChangeAsync("PAGE", id, "UPDATE", before, updated, $"Updated page {updated.Slug}", cancellationToken);
        return Ok(updated);
    }

    [HttpPost("pages/{id:long}/workflow")]
    public async Task<IActionResult> UpdatePageWorkflow(long id, ContentPageWorkflowRequest request, CancellationToken cancellationToken)
    {
        var before = await _repository.GetPageByIdAsync(id, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var updated = await _repository.UpdateContentPageWorkflowAsync(id, Stamp(request), cancellationToken);
        if (updated == null)
        {
            return NotFound();
        }

        await RecordChangeAsync("PAGE", id, $"WORKFLOW_{request.Action}", before, updated, request.Note, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("pages/{id:long}")]
    public async Task<IActionResult> DeletePage(long id, CancellationToken cancellationToken)
    {
        var before = await _repository.GetPageByIdAsync(id, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var affected = await _repository.ArchiveContentPageAsync(id, cancellationToken);
        if (affected == 0)
        {
            return NotFound();
        }

        var after = await _repository.GetPageByIdAsync(id, cancellationToken);
        await RecordChangeAsync("PAGE", id, "ARCHIVE", before, after, $"Archived page {before.Slug}", cancellationToken);
        return NoContent();
    }

    [HttpGet("faq/categories")]
    public async Task<IActionResult> GetFaqCategories([FromQuery] string? moduleCode, [FromQuery] string? query, [FromQuery] bool includeInactive = true, CancellationToken cancellationToken = default)
        => Ok(await _repository.GetAdminFaqCategoriesAsync(moduleCode, query, includeInactive, cancellationToken));

    [HttpPost("faq/categories")]
    public async Task<IActionResult> CreateFaqCategory(UpsertFaqCategoryRequest request, CancellationToken cancellationToken)
    {
        var created = await _repository.CreateFaqCategoryAsync(Stamp(request), cancellationToken);
        if (created == null)
        {
            return BadRequest(new { error = "unable to create faq category" });
        }

        await RecordChangeAsync("FAQ_CATEGORY", created.Id, "CREATE", null, created, $"Created FAQ category {created.Name}", cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpGet("faq/categories/{id:int}")]
    public async Task<IActionResult> GetFaqCategory(int id, CancellationToken cancellationToken)
    {
        var item = await _repository.GetFaqCategoryByIdAsync(id, true, cancellationToken);
        return item == null ? NotFound() : Ok(item);
    }

    [HttpPut("faq/categories/{id:int}")]
    public async Task<IActionResult> UpdateFaqCategory(int id, UpsertFaqCategoryRequest request, CancellationToken cancellationToken)
    {
        var before = await _repository.GetFaqCategoryByIdAsync(id, true, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var updated = await _repository.UpdateFaqCategoryAsync(id, Stamp(request), cancellationToken);
        if (updated == null)
        {
            return NotFound();
        }

        await RecordChangeAsync("FAQ_CATEGORY", id, "UPDATE", before, updated, $"Updated FAQ category {updated.Name}", cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("faq/categories/{id:int}")]
    public async Task<IActionResult> DeleteFaqCategory(int id, CancellationToken cancellationToken)
    {
        var before = await _repository.GetFaqCategoryByIdAsync(id, true, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var affected = await _repository.DeleteFaqCategoryAsync(id, cancellationToken);
        if (affected == 0)
        {
            return NotFound();
        }

        var after = await _repository.GetFaqCategoryByIdAsync(id, true, cancellationToken);
        await RecordChangeAsync("FAQ_CATEGORY", id, "DELETE", before, after, $"Disabled FAQ category {before.Name}", cancellationToken);
        return NoContent();
    }

    [HttpGet("faqs")]
    public async Task<IActionResult> GetFaqs([FromQuery] string? moduleCode, [FromQuery] int? categoryId, [FromQuery] string? query, CancellationToken cancellationToken)
        => Ok(await _repository.GetAdminFaqsAsync(moduleCode, categoryId, query, cancellationToken));

    [HttpGet("faqs/{id:long}")]
    public async Task<IActionResult> GetFaq(long id, CancellationToken cancellationToken)
    {
        var item = await _repository.GetFaqByIdAsync(id, true, cancellationToken);
        return item == null ? NotFound() : Ok(item);
    }

    [HttpPost("faqs")]
    public async Task<IActionResult> CreateFaq(UpsertFaqRequest request, CancellationToken cancellationToken)
    {
        var created = await _repository.CreateFaqAsync(Stamp(request), cancellationToken);
        if (created == null)
        {
            return BadRequest(new { error = "unable to create faq" });
        }

        await RecordChangeAsync("FAQ", created.Id, "CREATE", null, created, $"Created FAQ {created.Question}", cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("faqs/{id:long}")]
    public async Task<IActionResult> UpdateFaq(long id, UpsertFaqRequest request, CancellationToken cancellationToken)
    {
        var before = await _repository.GetFaqByIdAsync(id, true, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var updated = await _repository.UpdateFaqAsync(id, Stamp(request), cancellationToken);
        if (updated == null)
        {
            return NotFound();
        }

        await RecordChangeAsync("FAQ", id, "UPDATE", before, updated, $"Updated FAQ {updated.Question}", cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("faqs/{id:long}")]
    public async Task<IActionResult> DeleteFaq(long id, CancellationToken cancellationToken)
    {
        var before = await _repository.GetFaqByIdAsync(id, true, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var affected = await _repository.DeleteFaqAsync(id, cancellationToken);
        if (affected == 0)
        {
            return NotFound();
        }

        var after = await _repository.GetFaqByIdAsync(id, true, cancellationToken);
        await RecordChangeAsync("FAQ", id, "DELETE", before, after, $"Disabled FAQ {before.Question}", cancellationToken);
        return NoContent();
    }

    [HttpGet("procedure/categories")]
    public async Task<IActionResult> GetProcedureCategories([FromQuery] string? query, [FromQuery] bool includeInactive = true, CancellationToken cancellationToken = default)
        => Ok(await _repository.GetAdminProcedureCategoriesAsync(query, includeInactive, cancellationToken));

    [HttpPost("procedure/categories")]
    public async Task<IActionResult> CreateProcedureCategory(UpsertProcedureCategoryRequest request, CancellationToken cancellationToken)
    {
        var created = await _repository.CreateProcedureCategoryAsync(Stamp(request), cancellationToken);
        if (created == null)
        {
            return BadRequest(new { error = "unable to create procedure category" });
        }

        await RecordChangeAsync("PROCEDURE_CATEGORY", created.Id, "CREATE", null, created, $"Created procedure category {created.Name}", cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpGet("procedure/categories/{id:int}")]
    public async Task<IActionResult> GetProcedureCategory(int id, CancellationToken cancellationToken)
    {
        var item = await _repository.GetProcedureCategoryByIdAsync(id, true, cancellationToken);
        return item == null ? NotFound() : Ok(item);
    }

    [HttpPut("procedure/categories/{id:int}")]
    public async Task<IActionResult> UpdateProcedureCategory(int id, UpsertProcedureCategoryRequest request, CancellationToken cancellationToken)
    {
        var before = await _repository.GetProcedureCategoryByIdAsync(id, true, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var updated = await _repository.UpdateProcedureCategoryAsync(id, Stamp(request), cancellationToken);
        if (updated == null)
        {
            return NotFound();
        }

        await RecordChangeAsync("PROCEDURE_CATEGORY", id, "UPDATE", before, updated, $"Updated procedure category {updated.Name}", cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("procedure/categories/{id:int}")]
    public async Task<IActionResult> DeleteProcedureCategory(int id, CancellationToken cancellationToken)
    {
        var before = await _repository.GetProcedureCategoryByIdAsync(id, true, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var affected = await _repository.DeleteProcedureCategoryAsync(id, cancellationToken);
        if (affected == 0)
        {
            return NotFound();
        }

        var after = await _repository.GetProcedureCategoryByIdAsync(id, true, cancellationToken);
        await RecordChangeAsync("PROCEDURE_CATEGORY", id, "DELETE", before, after, $"Disabled procedure category {before.Name}", cancellationToken);
        return NoContent();
    }

    [HttpGet("procedures")]
    public async Task<IActionResult> GetProcedures([FromQuery] int? categoryId, [FromQuery] string? query, CancellationToken cancellationToken)
        => Ok(await _repository.GetAdminProceduresAsync(categoryId, query, cancellationToken));

    [HttpGet("procedures/{id:long}")]
    public async Task<IActionResult> GetProcedure(long id, CancellationToken cancellationToken)
    {
        var item = await _repository.GetProcedureByIdAsync(id, true, cancellationToken);
        return item == null ? NotFound() : Ok(item);
    }

    [HttpPost("procedures")]
    public async Task<IActionResult> CreateProcedure(UpsertProcedureRequest request, CancellationToken cancellationToken)
    {
        var created = await _repository.CreateProcedureAsync(Stamp(request), cancellationToken);
        if (created == null)
        {
            return BadRequest(new { error = "unable to create procedure" });
        }

        await RecordChangeAsync("PROCEDURE", created.Id, "CREATE", null, created, $"Created procedure {created.Name}", cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("procedures/{id:long}")]
    public async Task<IActionResult> UpdateProcedure(long id, UpsertProcedureRequest request, CancellationToken cancellationToken)
    {
        var before = await _repository.GetProcedureByIdAsync(id, true, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var updated = await _repository.UpdateProcedureAsync(id, Stamp(request), cancellationToken);
        if (updated == null)
        {
            return NotFound();
        }

        await RecordChangeAsync("PROCEDURE", id, "UPDATE", before, updated, $"Updated procedure {updated.Name}", cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("procedures/{id:long}")]
    public async Task<IActionResult> DeleteProcedure(long id, CancellationToken cancellationToken)
    {
        var before = await _repository.GetProcedureByIdAsync(id, true, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var affected = await _repository.DeleteProcedureAsync(id, cancellationToken);
        if (affected == 0)
        {
            return NotFound();
        }

        var after = await _repository.GetProcedureByIdAsync(id, true, cancellationToken);
        await RecordChangeAsync("PROCEDURE", id, "DELETE", before, after, $"Disabled procedure {before.Name}", cancellationToken);
        return NoContent();
    }

    [HttpGet("admissions/checklists")]
    public async Task<IActionResult> GetAdmissionChecklists([FromQuery] string? year, [FromQuery] string? audience, [FromQuery] bool includeInactive = true, CancellationToken cancellationToken = default)
        => Ok(await _repository.GetAdminAdmissionChecklistsAsync(year, audience, includeInactive, cancellationToken));

    [HttpPost("admissions/checklists")]
    public async Task<IActionResult> CreateAdmissionChecklist(UpsertAdmissionChecklistRequest request, CancellationToken cancellationToken)
    {
        var created = await _repository.CreateAdmissionChecklistAsync(Stamp(request), cancellationToken);
        if (created == null)
        {
            return BadRequest(new { error = "unable to create admission checklist" });
        }

        await RecordChangeAsync("ADMISSION_CHECKLIST", created.Id, "CREATE", null, created, $"Created admission checklist {created.Name}", cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpGet("admissions/checklists/{id:long}")]
    public async Task<IActionResult> GetAdmissionChecklist(long id, CancellationToken cancellationToken)
    {
        var item = await _repository.GetAdmissionChecklistByIdAsync(id, true, cancellationToken);
        return item == null ? NotFound() : Ok(item);
    }

    [HttpPut("admissions/checklists/{id:long}")]
    public async Task<IActionResult> UpdateAdmissionChecklist(long id, UpsertAdmissionChecklistRequest request, CancellationToken cancellationToken)
    {
        var before = await _repository.GetAdmissionChecklistByIdAsync(id, true, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var updated = await _repository.UpdateAdmissionChecklistAsync(id, Stamp(request), cancellationToken);
        if (updated == null)
        {
            return NotFound();
        }

        await RecordChangeAsync("ADMISSION_CHECKLIST", id, "UPDATE", before, updated, $"Updated admission checklist {updated.Name}", cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("admissions/checklists/{id:long}")]
    public async Task<IActionResult> DeleteAdmissionChecklist(long id, CancellationToken cancellationToken)
    {
        var before = await _repository.GetAdmissionChecklistByIdAsync(id, true, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var affected = await _repository.DeleteAdmissionChecklistAsync(id, cancellationToken);
        if (affected == 0)
        {
            return NotFound();
        }

        var after = await _repository.GetAdmissionChecklistByIdAsync(id, true, cancellationToken);
        await RecordChangeAsync("ADMISSION_CHECKLIST", id, "DELETE", before, after, $"Disabled admission checklist {before.Name}", cancellationToken);
        return NoContent();
    }

    [HttpGet("admissions/steps")]
    public async Task<IActionResult> GetAdmissionSteps([FromQuery] long? checklistId, [FromQuery] string? query, CancellationToken cancellationToken)
        => Ok(await _repository.GetAdminAdmissionStepsAsync(checklistId, query, cancellationToken));

    [HttpPost("admissions/steps")]
    public async Task<IActionResult> CreateAdmissionStep(UpsertAdmissionStepRequest request, CancellationToken cancellationToken)
    {
        var created = await _repository.CreateAdmissionStepAsync(Stamp(request), cancellationToken);
        if (created == null)
        {
            return BadRequest(new { error = "unable to create admission step" });
        }

        await RecordChangeAsync("ADMISSION_STEP", created.Id, "CREATE", null, created, $"Created admission step {created.Name}", cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpGet("admissions/steps/{id:long}")]
    public async Task<IActionResult> GetAdmissionStep(long id, CancellationToken cancellationToken)
    {
        var item = await _repository.GetAdmissionStepByIdAsync(id, cancellationToken);
        return item == null ? NotFound() : Ok(item);
    }

    [HttpPut("admissions/steps/{id:long}")]
    public async Task<IActionResult> UpdateAdmissionStep(long id, UpsertAdmissionStepRequest request, CancellationToken cancellationToken)
    {
        var before = await _repository.GetAdmissionStepByIdAsync(id, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var updated = await _repository.UpdateAdmissionStepAsync(id, Stamp(request), cancellationToken);
        if (updated == null)
        {
            return NotFound();
        }

        await RecordChangeAsync("ADMISSION_STEP", id, "UPDATE", before, updated, $"Updated admission step {updated.Name}", cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("admissions/steps/{id:long}")]
    public async Task<IActionResult> DeleteAdmissionStep(long id, CancellationToken cancellationToken)
    {
        var before = await _repository.GetAdmissionStepByIdAsync(id, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var affected = await _repository.DeleteAdmissionStepAsync(id, cancellationToken);
        if (affected == 0)
        {
            return NotFound();
        }

        await RecordChangeAsync("ADMISSION_STEP", id, "DELETE", before, null, $"Deleted admission step {before.Name}", cancellationToken);
        return NoContent();
    }

    [HttpGet("admissions/schedules")]
    public async Task<IActionResult> GetAdmissionSchedules([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] bool includeInactive = true, CancellationToken cancellationToken = default)
        => Ok(await _repository.GetAdminAdmissionSchedulesAsync(from, to, includeInactive, cancellationToken));

    [HttpPost("admissions/schedules")]
    public async Task<IActionResult> CreateAdmissionSchedule(UpsertAdmissionScheduleRequest request, CancellationToken cancellationToken)
    {
        var created = await _repository.CreateAdmissionScheduleAsync(Stamp(request), cancellationToken);
        if (created == null)
        {
            return BadRequest(new { error = "unable to create admission schedule" });
        }

        await RecordChangeAsync("ADMISSION_SCHEDULE", created.Id, "CREATE", null, created, $"Created admission schedule {created.Title}", cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpGet("admissions/schedules/{id:long}")]
    public async Task<IActionResult> GetAdmissionSchedule(long id, CancellationToken cancellationToken)
    {
        var item = await _repository.GetAdmissionScheduleByIdAsync(id, true, cancellationToken);
        return item == null ? NotFound() : Ok(item);
    }

    [HttpPut("admissions/schedules/{id:long}")]
    public async Task<IActionResult> UpdateAdmissionSchedule(long id, UpsertAdmissionScheduleRequest request, CancellationToken cancellationToken)
    {
        var before = await _repository.GetAdmissionScheduleByIdAsync(id, true, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var updated = await _repository.UpdateAdmissionScheduleAsync(id, Stamp(request), cancellationToken);
        if (updated == null)
        {
            return NotFound();
        }

        await RecordChangeAsync("ADMISSION_SCHEDULE", id, "UPDATE", before, updated, $"Updated admission schedule {updated.Title}", cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("admissions/schedules/{id:long}")]
    public async Task<IActionResult> DeleteAdmissionSchedule(long id, CancellationToken cancellationToken)
    {
        var before = await _repository.GetAdmissionScheduleByIdAsync(id, true, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var affected = await _repository.DeleteAdmissionScheduleAsync(id, cancellationToken);
        if (affected == 0)
        {
            return NotFound();
        }

        var after = await _repository.GetAdmissionScheduleByIdAsync(id, true, cancellationToken);
        await RecordChangeAsync("ADMISSION_SCHEDULE", id, "DELETE", before, after, $"Disabled admission schedule {before.Title}", cancellationToken);
        return NoContent();
    }

    [HttpGet("tuition-policies")]
    public async Task<IActionResult> GetTuitionPolicies([FromQuery] string? year, [FromQuery] string? programName, [FromQuery] bool includeInactive = true, CancellationToken cancellationToken = default)
        => Ok(await _repository.GetAdminTuitionPoliciesAsync(year, programName, includeInactive, cancellationToken));

    [HttpPost("tuition-policies")]
    public async Task<IActionResult> CreateTuitionPolicy(UpsertTuitionPolicyRequest request, CancellationToken cancellationToken)
    {
        var created = await _repository.CreateTuitionPolicyAsync(Stamp(request), cancellationToken);
        if (created == null)
        {
            return BadRequest(new { error = "unable to create tuition policy" });
        }

        await RecordChangeAsync("TUITION_POLICY", created.Id, "CREATE", null, created, $"Created tuition policy {created.Title}", cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpGet("tuition-policies/{id:long}")]
    public async Task<IActionResult> GetTuitionPolicy(long id, CancellationToken cancellationToken)
    {
        var item = await _repository.GetTuitionPolicyByIdAsync(id, true, cancellationToken);
        return item == null ? NotFound() : Ok(item);
    }

    [HttpPut("tuition-policies/{id:long}")]
    public async Task<IActionResult> UpdateTuitionPolicy(long id, UpsertTuitionPolicyRequest request, CancellationToken cancellationToken)
    {
        var before = await _repository.GetTuitionPolicyByIdAsync(id, true, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var updated = await _repository.UpdateTuitionPolicyAsync(id, Stamp(request), cancellationToken);
        if (updated == null)
        {
            return NotFound();
        }

        await RecordChangeAsync("TUITION_POLICY", id, "UPDATE", before, updated, $"Updated tuition policy {updated.Title}", cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("tuition-policies/{id:long}")]
    public async Task<IActionResult> DeleteTuitionPolicy(long id, CancellationToken cancellationToken)
    {
        var before = await _repository.GetTuitionPolicyByIdAsync(id, true, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var affected = await _repository.DeleteTuitionPolicyAsync(id, cancellationToken);
        if (affected == 0)
        {
            return NotFound();
        }

        var after = await _repository.GetTuitionPolicyByIdAsync(id, true, cancellationToken);
        await RecordChangeAsync("TUITION_POLICY", id, "DELETE", before, after, $"Disabled tuition policy {before.Title}", cancellationToken);
        return NoContent();
    }

    [HttpGet("payment-methods")]
    public async Task<IActionResult> GetPaymentMethods([FromQuery] string? query, [FromQuery] bool includeInactive = true, CancellationToken cancellationToken = default)
        => Ok(await _repository.GetAdminPaymentMethodsAsync(query, includeInactive, cancellationToken));

    [HttpPost("payment-methods")]
    public async Task<IActionResult> CreatePaymentMethod(UpsertPaymentMethodRequest request, CancellationToken cancellationToken)
    {
        var created = await _repository.CreatePaymentMethodAsync(Stamp(request), cancellationToken);
        if (created == null)
        {
            return BadRequest(new { error = "unable to create payment method" });
        }

        await RecordChangeAsync("PAYMENT_METHOD", created.Id, "CREATE", null, created, $"Created payment method {created.Name}", cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpGet("payment-methods/{id:long}")]
    public async Task<IActionResult> GetPaymentMethod(long id, CancellationToken cancellationToken)
    {
        var item = await _repository.GetPaymentMethodByIdAsync(id, true, cancellationToken);
        return item == null ? NotFound() : Ok(item);
    }

    [HttpPut("payment-methods/{id:long}")]
    public async Task<IActionResult> UpdatePaymentMethod(long id, UpsertPaymentMethodRequest request, CancellationToken cancellationToken)
    {
        var before = await _repository.GetPaymentMethodByIdAsync(id, true, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var updated = await _repository.UpdatePaymentMethodAsync(id, Stamp(request), cancellationToken);
        if (updated == null)
        {
            return NotFound();
        }

        await RecordChangeAsync("PAYMENT_METHOD", id, "UPDATE", before, updated, $"Updated payment method {updated.Name}", cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("payment-methods/{id:long}")]
    public async Task<IActionResult> DeletePaymentMethod(long id, CancellationToken cancellationToken)
    {
        var before = await _repository.GetPaymentMethodByIdAsync(id, true, cancellationToken);
        if (before == null)
        {
            return NotFound();
        }

        var affected = await _repository.DeletePaymentMethodAsync(id, cancellationToken);
        if (affected == 0)
        {
            return NotFound();
        }

        var after = await _repository.GetPaymentMethodByIdAsync(id, true, cancellationToken);
        await RecordChangeAsync("PAYMENT_METHOD", id, "DELETE", before, after, $"Disabled payment method {before.Name}", cancellationToken);
        return NoContent();
    }

    [HttpGet("export/{entityType}")]
    public async Task<IActionResult> ExportEntity(string entityType, [FromQuery] string format = "json", CancellationToken cancellationToken = default)
    {
        var payload = await ResolveExportPayloadAsync(entityType, cancellationToken);
        if (payload == null)
        {
            return NotFound(new { error = "unknown entityType" });
        }

        var fileName = $"tdmu-content-{entityType.ToLowerInvariant()}-{DateTime.UtcNow:yyyyMMddHHmmss}";
        if (string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase))
        {
            var csv = ToCsv(payload);
            return File(Encoding.UTF8.GetBytes(csv), "text/csv", $"{fileName}.csv");
        }

        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true });
        return File(Encoding.UTF8.GetBytes(json), "application/json", $"{fileName}.json");
    }

    private async Task<object?> ResolveExportPayloadAsync(string entityType, CancellationToken cancellationToken)
    {
        return entityType.Trim().ToLowerInvariant() switch
        {
            "organizations" => await _repository.GetAdminOrganizationsAsync(cancellationToken),
            "pages" => await _repository.GetAdminPagesAsync(null, null, cancellationToken),
            "faqcategories" or "faq-categories" => await _repository.GetAdminFaqCategoriesAsync(null, null, true, cancellationToken),
            "faqs" => await _repository.GetAdminFaqsAsync(null, null, null, cancellationToken),
            "procedurecategories" or "procedure-categories" => await _repository.GetAdminProcedureCategoriesAsync(null, true, cancellationToken),
            "procedures" => await _repository.GetAdminProceduresAsync(null, null, cancellationToken),
            "admissionchecklists" or "admission-checklists" => await _repository.GetAdminAdmissionChecklistsAsync(null, null, true, cancellationToken),
            "admissionsteps" or "admission-steps" => await _repository.GetAdminAdmissionStepsAsync(null, null, cancellationToken),
            "admissionschedules" or "admission-schedules" => await _repository.GetAdminAdmissionSchedulesAsync(null, null, true, cancellationToken),
            "tuitionpolicies" or "tuition-policies" => await _repository.GetAdminTuitionPoliciesAsync(null, null, true, cancellationToken),
            "paymentmethods" or "payment-methods" => await _repository.GetAdminPaymentMethodsAsync(null, true, cancellationToken),
            "uploads" => await _repository.GetMediaAssetsAsync(null, null, true, cancellationToken),
            "auditlogs" or "audit-logs" => await _repository.GetAuditLogsAsync(null, null, 1000, cancellationToken),
            _ => null
        };
    }

    private async Task RecordChangeAsync(string entityType, long entityId, string action, object? before, object? after, string? note, CancellationToken cancellationToken)
    {
        await _repository.WriteAuditLogAsync(entityType, entityId, action, note, before, after, GetActorUserId(), GetActorName(), GetIpAddress(), GetUserAgent(), cancellationToken);
        var snapshot = after ?? before;
        if (snapshot != null)
        {
            await _repository.SaveVersionSnapshotAsync(entityType, entityId, action, snapshot, note, GetActorUserId(), cancellationToken);
        }
    }

    private long? GetActorUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? User.FindFirstValue("user_id");
        return long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    private string? GetActorName()
        => User.FindFirstValue("name") ?? User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue("preferred_username") ?? User.Identity?.Name;

    private string? GetIpAddress() => HttpContext.Connection.RemoteIpAddress?.ToString();

    private string? GetUserAgent() => Request.Headers["User-Agent"].ToString();

    private UpsertOrganizationRequest Stamp(UpsertOrganizationRequest request)
        => request with { CreatorIdFromAuth = request.CreatorIdFromAuth ?? GetActorUserId(), UpdaterIdFromAuth = request.UpdaterIdFromAuth ?? GetActorUserId() };

    private UpsertContentPageRequest Stamp(UpsertContentPageRequest request)
        => request with { CreatorIdFromAuth = request.CreatorIdFromAuth ?? GetActorUserId(), ApproverIdFromAuth = request.ApproverIdFromAuth ?? GetActorUserId() };

    private UpsertFaqCategoryRequest Stamp(UpsertFaqCategoryRequest request)
        => request with { CreatorIdFromAuth = request.CreatorIdFromAuth ?? GetActorUserId() };

    private UpsertFaqRequest Stamp(UpsertFaqRequest request)
        => request with { CreatorIdFromAuth = request.CreatorIdFromAuth ?? GetActorUserId(), ApproverIdFromAuth = request.ApproverIdFromAuth ?? GetActorUserId() };

    private UpsertProcedureCategoryRequest Stamp(UpsertProcedureCategoryRequest request)
        => request with { CreatorIdFromAuth = request.CreatorIdFromAuth ?? GetActorUserId() };

    private UpsertProcedureRequest Stamp(UpsertProcedureRequest request)
        => request with { CreatorIdFromAuth = request.CreatorIdFromAuth ?? GetActorUserId(), ApproverIdFromAuth = request.ApproverIdFromAuth ?? GetActorUserId() };

    private UpsertAdmissionChecklistRequest Stamp(UpsertAdmissionChecklistRequest request)
        => request with { CreatorIdFromAuth = request.CreatorIdFromAuth ?? GetActorUserId() };

    private UpsertAdmissionStepRequest Stamp(UpsertAdmissionStepRequest request)
        => request with { CreatorIdFromAuth = request.CreatorIdFromAuth ?? GetActorUserId() };

    private UpsertAdmissionScheduleRequest Stamp(UpsertAdmissionScheduleRequest request)
        => request with { CreatorIdFromAuth = request.CreatorIdFromAuth ?? GetActorUserId() };

    private UpsertTuitionPolicyRequest Stamp(UpsertTuitionPolicyRequest request)
        => request with { CreatorIdFromAuth = request.CreatorIdFromAuth ?? GetActorUserId() };

    private UpsertPaymentMethodRequest Stamp(UpsertPaymentMethodRequest request)
        => request with { CreatorIdFromAuth = request.CreatorIdFromAuth ?? GetActorUserId() };

    private ContentPageWorkflowRequest Stamp(ContentPageWorkflowRequest request)
        => request with { ApproverIdFromAuth = request.ApproverIdFromAuth ?? GetActorUserId() };

    private static string ToCsv(object payload)
    {
        var json = JsonSerializer.SerializeToNode(payload) as JsonArray;
        if (json == null || json.Count == 0)
        {
            return string.Empty;
        }

        var columns = new List<string>();
        var knownColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var node in json)
        {
            if (node is not JsonObject obj) continue;
            foreach (var key in obj.Select(static kvp => kvp.Key))
            {
                if (knownColumns.Add(key))
                {
                    columns.Add(key);
                }
            }
        }

        var sb = new StringBuilder();
        sb.AppendLine(string.Join(',', columns.Select(EscapeCsv)));
        foreach (var node in json)
        {
            if (node is not JsonObject obj) continue;
            sb.AppendLine(string.Join(',', columns.Select(column => EscapeCsv(obj[column]?.ToJsonString() ?? string.Empty))));
        }
        return sb.ToString();
    }

    private static string EscapeCsv(string? value)
    {
        var text = value ?? string.Empty;
        text = text.Trim('"');
        text = text.Replace("\r", " ").Replace("\n", " ");
        if (text.Contains(',') || text.Contains('"'))
        {
            text = "\"" + text.Replace("\"", "\"\"") + "\"";
        }
        return text;
    }
}
