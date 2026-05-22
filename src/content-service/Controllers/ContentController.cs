using content_service.Services;
using Microsoft.AspNetCore.Mvc;

namespace content_service.Controllers;

[ApiController]
[Route("api/content")]
public class ContentController : ControllerBase
{
    private readonly ContentRepository _repository;

    public ContentController(ContentRepository repository)
    {
        _repository = repository;
    }

    [HttpGet("health")]
    public async Task<IActionResult> Health(CancellationToken cancellationToken)
    {
        var connected = await _repository.CanConnectAsync(cancellationToken);
        return Ok(new { service = "content-service", database = "tdmu_content_db", connected });
    }

    [HttpGet("organizations")]
    public async Task<IActionResult> GetOrganizations(CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetOrganizationsAsync(cancellationToken));
    }

    [HttpGet("pages")]
    public async Task<IActionResult> GetPages([FromQuery] string? group, CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetPagesAsync(group, cancellationToken));
    }

    [HttpGet("pages/{slug}")]
    public async Task<IActionResult> GetPageBySlug(string slug, CancellationToken cancellationToken)
    {
        var page = await _repository.GetPageBySlugAsync(slug, cancellationToken);
        return page == null ? NotFound() : Ok(page);
    }

    [HttpGet("faq/categories")]
    public async Task<IActionResult> GetFaqCategories(CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetFaqCategoriesAsync(cancellationToken));
    }

    [HttpGet("faqs")]
    public async Task<IActionResult> GetFaqs(
        [FromQuery] string? moduleCode,
        [FromQuery] int? categoryId,
        [FromQuery] string? query,
        CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetFaqsAsync(moduleCode, categoryId, query, cancellationToken));
    }

    [HttpGet("procedure/categories")]
    public async Task<IActionResult> GetProcedureCategories(CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetProcedureCategoriesAsync(cancellationToken));
    }

    [HttpGet("procedures")]
    public async Task<IActionResult> GetProcedures(
        [FromQuery] int? categoryId,
        [FromQuery] string? query,
        CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetProceduresAsync(categoryId, query, cancellationToken));
    }

    [HttpGet("admissions/checklists")]
    public async Task<IActionResult> GetAdmissionChecklists(CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetAdmissionChecklistsAsync(cancellationToken));
    }

    [HttpGet("admissions/steps")]
    public async Task<IActionResult> GetAdmissionSteps([FromQuery] long? checklistId, CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetAdmissionStepsAsync(checklistId, cancellationToken));
    }

    [HttpGet("admissions/schedules")]
    public async Task<IActionResult> GetAdmissionSchedules(CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetAdmissionSchedulesAsync(cancellationToken));
    }

    [HttpGet("tuition-policies")]
    public async Task<IActionResult> GetTuitionPolicies(CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetTuitionPoliciesAsync(cancellationToken));
    }

    [HttpGet("payment-methods")]
    public async Task<IActionResult> GetPaymentMethods(CancellationToken cancellationToken)
    {
        return Ok(await _repository.GetPaymentMethodsAsync(cancellationToken));
    }
}
