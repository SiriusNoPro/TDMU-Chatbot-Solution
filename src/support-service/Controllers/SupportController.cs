using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using support_service.Models;
using support_service.Services;

namespace support_service.Controllers;

[ApiController]
[Route("api/support")]
public class SupportController : ControllerBase
{
    private readonly SupportRepository _repository;
    private readonly CloudinaryStorageService _cloudinaryStorage;
    private readonly SupportEmailService _supportEmailService;
    private readonly ILogger<SupportController> _logger;

    public SupportController(
        SupportRepository repository,
        CloudinaryStorageService cloudinaryStorage,
        SupportEmailService supportEmailService,
        ILogger<SupportController> logger)
    {
        _repository = repository;
        _cloudinaryStorage = cloudinaryStorage;
        _supportEmailService = supportEmailService;
        _logger = logger;
    }

    [AllowAnonymous]
    [HttpGet("health")]
    public async Task<IActionResult> Health(CancellationToken cancellationToken)
    {
        var connected = await _repository.CanConnectAsync(cancellationToken);
        return Ok(new { service = "support-service", database = "tdmu_support_db", connected });
    }

    [AllowAnonymous]
    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories([FromQuery] bool includeInactive, CancellationToken cancellationToken)
        => Ok(await _repository.GetCategoriesAsync(includeInactive, cancellationToken));

    [AllowAnonymous]
    [HttpGet("categories/{categoryId:long}")]
    public async Task<IActionResult> GetCategory(long categoryId, [FromQuery] bool includeInactive, CancellationToken cancellationToken)
    {
        var category = await _repository.GetCategoryByIdAsync(categoryId, includeInactive, cancellationToken);
        return category == null ? NotFound() : Ok(category);
    }

    [Authorize(Policy = "SupportAdmin")]
    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory([FromBody] UpsertSupportCategoryRequest request, CancellationToken cancellationToken)
    {
        try
        {
            request.CreatorIdFromAuth ??= GetActorId();
            var category = await _repository.CreateCategoryAsync(request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, category);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Policy = "SupportAdmin")]
    [HttpPut("categories/{categoryId:long}")]
    public async Task<IActionResult> UpdateCategory(long categoryId, [FromBody] UpsertSupportCategoryRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var category = await _repository.UpdateCategoryAsync(categoryId, request, cancellationToken);
            return category == null ? NotFound() : Ok(category);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Policy = "SupportAdmin")]
    [HttpDelete("categories/{categoryId:long}")]
    public async Task<IActionResult> DeleteCategory(long categoryId, CancellationToken cancellationToken)
        => await _repository.DeleteCategoryAsync(categoryId, cancellationToken) == 0 ? NotFound() : NoContent();

    [Authorize(Policy = "SupportAdmin")]
    [HttpGet("tickets")]
    public async Task<IActionResult> GetTickets(
        [FromQuery] string? status,
        [FromQuery] string? priority,
        [FromQuery] long? requesterId,
        [FromQuery] string? requesterEmail,
        [FromQuery] long? assignedUserId,
        [FromQuery] long? categoryId,
        [FromQuery] string? query,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _repository.GetTicketsAsync(status, priority, requesterId, requesterEmail, assignedUserId, categoryId, query, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Policy = "SupportAdmin")]
    [HttpGet("tickets/stats")]
    public async Task<IActionResult> GetTicketStats(CancellationToken cancellationToken)
        => Ok(await _repository.GetTicketStatsAsync(cancellationToken));

    [Authorize(Policy = "SupportAdmin")]
    [HttpGet("tickets/{ticketId:long}")]
    public async Task<IActionResult> GetTicket(long ticketId, CancellationToken cancellationToken)
    {
        var ticket = await _repository.GetTicketByIdAsync(ticketId, cancellationToken);
        return ticket == null ? NotFound() : Ok(ticket);
    }

    [AllowAnonymous]
    [HttpGet("tickets/by-code/{code}")]
    public async Task<IActionResult> GetTicketByCode(string code, CancellationToken cancellationToken)
    {
        try
        {
            var ticket = await _repository.GetTicketByCodeAsync(code, cancellationToken);
            return ticket == null ? NotFound() : Ok(ticket);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [AllowAnonymous]
    [HttpGet("tickets/by-email/{email}")]
    public async Task<IActionResult> GetTicketsByRequesterEmail(string email, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _repository.GetTicketsByRequesterEmailAsync(email, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [AllowAnonymous]
    [HttpPost("tickets")]
    public async Task<IActionResult> CreateTicket([FromBody] CreateSupportTicketRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var ticket = await _repository.CreateTicketAsync(request, cancellationToken);
            await _repository.AddTicketLogAsync(ticket.Id, new TicketLogRequest
            {
                ActorIdFromAuth = request.RequesterIdFromAuth,
                ActorName = request.RequesterName,
                Action = "CREATED",
                Content = "Ticket created."
            }, cancellationToken);
            await TrySendTicketConfirmationAsync(ticket, Array.Empty<SupportAttachmentDto>(), cancellationToken);
            return CreatedAtAction(nameof(GetTicketByCode), new { code = ticket.Code }, ticket);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [AllowAnonymous]
    [HttpPost("tickets/with-files")]
    [RequestFormLimits(MultipartBodyLengthLimit = 52428800)]
    [RequestSizeLimit(52428800)]
    public async Task<IActionResult> CreateTicketWithFiles([FromForm] CreateSupportTicketWithFilesRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var ticketRequest = new CreateSupportTicketRequest
            {
                CategoryId = request.CategoryId,
                Subject = request.Subject,
                Description = request.Description,
                RequesterIdFromAuth = request.RequesterIdFromAuth,
                RequesterRoleScope = request.RequesterRoleScope,
                RequesterName = request.RequesterName,
                RequesterEmail = request.RequesterEmail,
                Priority = request.Priority,
                RelatedLocation = request.RelatedLocation,
                RelatedRoomIdFromMap = request.RelatedRoomIdFromMap,
                SourcePage = request.SourcePage,
                AssignedUnitIdFromContent = request.AssignedUnitIdFromContent,
                AssignedUserIdFromAuth = request.AssignedUserIdFromAuth
            };

            var ticket = await _repository.CreateTicketAsync(ticketRequest, cancellationToken);
            await _repository.AddTicketLogAsync(ticket.Id, new TicketLogRequest
            {
                ActorIdFromAuth = request.RequesterIdFromAuth,
                ActorName = request.RequesterName,
                Action = "CREATED",
                Content = request.Files.Count > 0 ? "Ticket created with attachments." : "Ticket created."
            }, cancellationToken);
            var attachments = await UploadAttachmentsAsync(ticket, request.Files, null, request.RequesterName, request.RequesterEmail, cancellationToken);
            await TrySendTicketConfirmationAsync(ticket, attachments, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, new { ticket, attachments });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Policy = "SupportAdmin")]
    [HttpPatch("tickets/{ticketId:long}")]
    public async Task<IActionResult> UpdateTicket(long ticketId, [FromBody] UpdateSupportTicketRequest request, CancellationToken cancellationToken)
    {
        try
        {
            request.ActorIdFromAuth ??= GetActorId();
            request.ActorName ??= GetActorName();
            var ticket = await _repository.ApplyTicketWorkflowAsync(ticketId, request, cancellationToken);
            return ticket == null ? NotFound() : Ok(ticket);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Policy = "SupportAdmin")]
    [HttpGet("tickets/{ticketId:long}/messages")]
    public async Task<IActionResult> GetMessages(long ticketId, [FromQuery] bool includeInternal, CancellationToken cancellationToken)
        => Ok(await _repository.GetMessagesAsync(ticketId, includeInternal, cancellationToken));

    [Authorize(Policy = "SupportAdmin")]
    [HttpGet("tickets/{ticketId:long}/attachments")]
    public async Task<IActionResult> GetAttachments(long ticketId, [FromQuery] long? messageId, CancellationToken cancellationToken)
        => Ok(await _repository.GetAttachmentsAsync(ticketId, messageId, cancellationToken));

    [AllowAnonymous]
    [HttpPost("tickets/{ticketId:long}/messages")]
    public async Task<IActionResult> AddMessage(long ticketId, [FromBody] CreateSupportMessageRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var ticket = await _repository.GetTicketByIdAsync(ticketId, cancellationToken);
            if (ticket == null)
            {
                return NotFound();
            }

            var message = await _repository.AddMessageAsync(ticketId, request, cancellationToken);
            await _repository.AddTicketLogAsync(ticketId, new TicketLogRequest
            {
                ActorIdFromAuth = request.SenderIdFromAuth,
                ActorName = request.SenderDisplayName,
                Action = request.InternalNote ? "INTERNAL_NOTE" : "REPLIED",
                Content = request.Content
            }, cancellationToken);
            return Created($"/api/support/tickets/{ticketId}/messages", message);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [AllowAnonymous]
    [HttpPost("tickets/{ticketId:long}/attachments")]
    [RequestFormLimits(MultipartBodyLengthLimit = 52428800)]
    [RequestSizeLimit(52428800)]
    public async Task<IActionResult> UploadTicketAttachments(long ticketId, [FromForm] List<IFormFile> files, [FromForm] string? uploadedByName, [FromForm] string? uploadedByEmail, CancellationToken cancellationToken)
    {
        try
        {
            var ticket = await _repository.GetTicketByIdAsync(ticketId, cancellationToken);
            if (ticket == null)
            {
                return NotFound();
            }

            var attachments = await UploadAttachmentsAsync(ticket, files, null, uploadedByName, uploadedByEmail, cancellationToken);
            await _repository.AddTicketLogAsync(ticketId, new TicketLogRequest
            {
                ActorName = uploadedByName,
                Action = "ATTACHMENT_UPLOADED",
                Content = $"Uploaded {attachments.Count} attachment(s)."
            }, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, attachments);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [AllowAnonymous]
    [HttpPost("tickets/{ticketId:long}/messages/with-files")]
    [RequestFormLimits(MultipartBodyLengthLimit = 52428800)]
    [RequestSizeLimit(52428800)]
    public async Task<IActionResult> AddMessageWithFiles(long ticketId, [FromForm] CreateSupportMessageWithFilesRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var ticket = await _repository.GetTicketByIdAsync(ticketId, cancellationToken);
            if (ticket == null)
            {
                return NotFound();
            }

            var messageRequest = new CreateSupportMessageRequest
            {
                SenderIdFromAuth = request.SenderIdFromAuth,
                SenderDisplayName = request.SenderDisplayName,
                SenderEmail = request.SenderEmail,
                Content = request.Content,
                InternalNote = request.InternalNote
            };

            var message = await _repository.AddMessageAsync(ticketId, messageRequest, cancellationToken);
            var attachments = await UploadAttachmentsAsync(ticket, request.Files, message.Id, request.SenderDisplayName, request.SenderEmail, cancellationToken);
            await _repository.AddTicketLogAsync(ticketId, new TicketLogRequest
            {
                ActorIdFromAuth = request.SenderIdFromAuth,
                ActorName = request.SenderDisplayName,
                Action = request.InternalNote ? "INTERNAL_NOTE" : "REPLIED",
                Content = request.Content
            }, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, new { message, attachments });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Policy = "SupportAdmin")]
    [HttpGet("feedbacks")]
    public async Task<IActionResult> GetFeedbacks([FromQuery] string? status, [FromQuery] string? type, [FromQuery] string? module, [FromQuery] string? priority, [FromQuery] string? query, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _repository.GetFeedbacksAsync(status, type, module, priority, query, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Policy = "SupportAdmin")]
    [HttpGet("feedbacks/stats")]
    public async Task<IActionResult> GetFeedbackStats(CancellationToken cancellationToken)
        => Ok(await _repository.GetFeedbackStatsAsync(cancellationToken));

    [Authorize(Policy = "SupportAdmin")]
    [HttpGet("feedbacks/{feedbackId:long}")]
    public async Task<IActionResult> GetFeedback(long feedbackId, CancellationToken cancellationToken)
    {
        var feedback = await _repository.GetFeedbackByIdAsync(feedbackId, cancellationToken);
        return feedback == null ? NotFound() : Ok(feedback);
    }

    [AllowAnonymous]
    [HttpPost("feedbacks")]
    public async Task<IActionResult> CreateFeedback([FromBody] CreateFeedbackRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var feedback = await _repository.CreateFeedbackAsync(request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, feedback);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Policy = "SupportAdmin")]
    [HttpPatch("feedbacks/{feedbackId:long}")]
    public async Task<IActionResult> UpdateFeedback(long feedbackId, [FromBody] UpdateFeedbackRequest request, CancellationToken cancellationToken)
    {
        try
        {
            request.ActorIdFromAuth ??= GetActorId();
            request.ActorName ??= GetActorName();
            var feedback = await _repository.ApplyFeedbackWorkflowAsync(feedbackId, request, cancellationToken);
            return feedback == null ? NotFound() : Ok(feedback);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Policy = "SupportAdmin")]
    [HttpGet("feedbacks/{feedbackId:long}/logs")]
    public async Task<IActionResult> GetFeedbackLogs(long feedbackId, CancellationToken cancellationToken)
        => Ok(await _repository.GetFeedbackLogsAsync(feedbackId, cancellationToken));

    [Authorize(Policy = "SupportAdmin")]
    [HttpPost("feedbacks/{feedbackId:long}/logs")]
    public async Task<IActionResult> AddFeedbackLog(long feedbackId, [FromBody] FeedbackLogRequest request, CancellationToken cancellationToken)
    {
        try
        {
            request.ActorIdFromAuth ??= GetActorId();
            request.ActorName ??= GetActorName();
            var log = await _repository.AddFeedbackLogAsync(feedbackId, request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, log);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Policy = "SupportAdmin")]
    [HttpGet("admin/tickets")]
    public async Task<IActionResult> AdminGetTickets(
        [FromQuery] string? status,
        [FromQuery] string? priority,
        [FromQuery] long? categoryId,
        [FromQuery] long? assignedUserId,
        [FromQuery] string? requesterEmail,
        [FromQuery] string? query,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => Ok(await _repository.GetAdminTicketsPageAsync(status, priority, categoryId, assignedUserId, requesterEmail, query, page, pageSize, cancellationToken));

    [Authorize(Policy = "SupportAdmin")]
    [HttpGet("admin/tickets/{ticketId:long}/logs")]
    public async Task<IActionResult> AdminGetTicketLogs(long ticketId, CancellationToken cancellationToken)
        => Ok(await _repository.GetTicketLogsAsync(ticketId, cancellationToken));

    [Authorize(Policy = "SupportAdmin")]
    [HttpPatch("admin/tickets/{ticketId:long}/workflow")]
    public async Task<IActionResult> AdminApplyTicketWorkflow(long ticketId, [FromBody] TicketWorkflowRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var update = new UpdateSupportTicketRequest
            {
                Status = request.Status,
                Priority = request.Priority,
                AssignedUnitIdFromContent = request.AssignedUnitIdFromContent,
                AssignedUserIdFromAuth = request.AssignedUserIdFromAuth,
                ResolutionNote = request.ResolutionNote,
                StatusReason = request.Note,
                ActorIdFromAuth = GetActorId(),
                ActorName = GetActorName()
            };
            var ticket = await _repository.ApplyTicketWorkflowAsync(ticketId, update, cancellationToken);
            return ticket == null ? NotFound() : Ok(ticket);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Policy = "SupportAdmin")]
    [HttpPost("admin/tickets/{ticketId:long}/replies")]
    public async Task<IActionResult> AdminReplyTicket(long ticketId, [FromBody] TicketReplyRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var ticket = await _repository.GetTicketByIdAsync(ticketId, cancellationToken);
            if (ticket == null)
            {
                return NotFound();
            }

            var reply = await _repository.AddAdminTicketReplyAsync(ticketId, new CreateSupportMessageRequest
            {
                SenderIdFromAuth = GetActorId(),
                SenderDisplayName = GetActorName(),
                Content = request.Content,
                InternalNote = request.InternalNote
            }, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, reply);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Policy = "SupportAdmin")]
    [HttpPut("admin/tickets/{ticketId:long}/workflow")]
    public Task<IActionResult> AdminApplyTicketWorkflowPut(long ticketId, [FromBody] TicketWorkflowRequest request, CancellationToken cancellationToken)
        => AdminApplyTicketWorkflow(ticketId, request, cancellationToken);

    [Authorize(Policy = "SupportAdmin")]
    [HttpPatch("admin/tickets/{ticketId:long}/assign")]
    public Task<IActionResult> AdminAssignTicket(long ticketId, [FromBody] AdminAssignTicketRequest request, CancellationToken cancellationToken)
        => AdminApplyTicketWorkflow(ticketId, new TicketWorkflowRequest
        {
            AssignedUserIdFromAuth = request.AssignedUserId,
            AssignedUnitIdFromContent = request.AssignedUnitIdFromContent,
            Note = request.Note
        }, cancellationToken);

    [Authorize(Policy = "SupportAdmin")]
    [HttpPatch("admin/tickets/{ticketId:long}/status")]
    public Task<IActionResult> AdminUpdateTicketStatus(long ticketId, [FromBody] AdminUpdateTicketStatusRequest request, CancellationToken cancellationToken)
        => AdminApplyTicketWorkflow(ticketId, new TicketWorkflowRequest
        {
            Status = request.Status,
            Note = request.Note
        }, cancellationToken);

    [Authorize(Policy = "SupportAdmin")]
    [HttpPatch("admin/tickets/{ticketId:long}/priority")]
    public Task<IActionResult> AdminUpdateTicketPriority(long ticketId, [FromBody] AdminUpdateTicketPriorityRequest request, CancellationToken cancellationToken)
        => AdminApplyTicketWorkflow(ticketId, new TicketWorkflowRequest
        {
            Priority = request.Priority,
            Note = request.Note
        }, cancellationToken);

    [Authorize(Policy = "SupportAdmin")]
    [HttpPatch("admin/tickets/{ticketId:long}/close")]
    public Task<IActionResult> AdminCloseTicket(long ticketId, [FromBody] AdminCloseTicketRequest request, CancellationToken cancellationToken)
        => AdminApplyTicketWorkflow(ticketId, new TicketWorkflowRequest
        {
            Status = "CLOSED",
            ResolutionNote = request.ResolutionNote
        }, cancellationToken);

    [Authorize(Policy = "SupportAdmin")]
    [HttpGet("admin/tickets/export")]
    public async Task<IActionResult> AdminExportTickets([FromQuery] string format = "csv", [FromQuery] string? status = null, [FromQuery] string? priority = null, [FromQuery] long? categoryId = null, [FromQuery] long? assignedUserId = null, [FromQuery] string? requesterEmail = null, [FromQuery] string? query = null, CancellationToken cancellationToken = default)
    {
        var items = await _repository.GetTicketsAsync(status, priority, null, requesterEmail, assignedUserId, categoryId, query, cancellationToken);
        return ExportTickets(items, format);
    }

    [Authorize(Policy = "SupportAdmin")]
    [HttpGet("admin/feedbacks")]
    public async Task<IActionResult> AdminGetFeedbacks([FromQuery] string? status = null, [FromQuery] string? type = null, [FromQuery] string? module = null, [FromQuery] string? priority = null, [FromQuery] string? query = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => Ok(await _repository.GetAdminFeedbacksPageAsync(status, type, module, priority, query, page, pageSize, cancellationToken));

    [Authorize(Policy = "SupportAdmin")]
    [HttpPatch("admin/feedbacks/{feedbackId:long}/workflow")]
    public async Task<IActionResult> AdminApplyFeedbackWorkflow(long feedbackId, [FromBody] FeedbackWorkflowRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _repository.ApplyFeedbackWorkflowAsync(feedbackId, new UpdateFeedbackRequest
            {
                Status = request.Status,
                Priority = request.Priority,
                AssignedUserIdFromAuth = request.AssignedUserIdFromAuth,
                AdminNote = request.Note,
                ActorIdFromAuth = GetActorId(),
                ActorName = GetActorName()
            }, cancellationToken);
            return updated == null ? NotFound() : Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Policy = "SupportAdmin")]
    [HttpPut("admin/feedbacks/{feedbackId:long}/workflow")]
    public Task<IActionResult> AdminApplyFeedbackWorkflowPut(long feedbackId, [FromBody] FeedbackWorkflowRequest request, CancellationToken cancellationToken)
        => AdminApplyFeedbackWorkflow(feedbackId, request, cancellationToken);

    [Authorize(Policy = "SupportAdmin")]
    [HttpPost("admin/feedbacks/{feedbackId:long}/replies")]
    public async Task<IActionResult> AdminReplyFeedback(long feedbackId, [FromBody] FeedbackReplyRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var feedback = await _repository.GetFeedbackByIdAsync(feedbackId, cancellationToken);
            if (feedback == null)
            {
                return NotFound();
            }

            var log = await _repository.AddAdminFeedbackReplyAsync(feedbackId, new FeedbackLogRequest
            {
                ActorIdFromAuth = GetActorId(),
                ActorName = GetActorName(),
                Action = "REPLIED",
                Content = request.Content
            }, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, log);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Policy = "SupportAdmin")]
    [HttpPatch("admin/feedbacks/{feedbackId:long}/status")]
    public Task<IActionResult> AdminUpdateFeedbackStatus(long feedbackId, [FromBody] AdminUpdateFeedbackStatusRequest request, CancellationToken cancellationToken)
        => AdminApplyFeedbackWorkflow(feedbackId, new FeedbackWorkflowRequest
        {
            Status = request.Status,
            Note = request.Note
        }, cancellationToken);

    [Authorize(Policy = "SupportAdmin")]
    [HttpGet("admin/feedbacks/export")]
    public async Task<IActionResult> AdminExportFeedbacks([FromQuery] string format = "csv", [FromQuery] string? status = null, [FromQuery] string? type = null, [FromQuery] string? module = null, [FromQuery] string? priority = null, [FromQuery] string? query = null, CancellationToken cancellationToken = default)
    {
        var items = await _repository.GetFeedbacksAsync(status, type, module, priority, query, cancellationToken);
        return ExportFeedbacks(items, format);
    }

    [Authorize(Policy = "SupportAdmin")]
    [HttpGet("admin/reports/summary")]
    public async Task<IActionResult> AdminGetReportSummary(CancellationToken cancellationToken)
        => Ok(await _repository.GetReportSummaryAsync(cancellationToken));

    private long? GetActorId()
    {
        var value = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("userId") ?? User.FindFirstValue("id");
        return long.TryParse(value, out var parsed) ? parsed : null;
    }

    private string? GetActorName()
        => User.FindFirstValue("name") ?? User.Identity?.Name ?? User.FindFirstValue(ClaimTypes.Name);

    private IActionResult ExportTickets(IReadOnlyList<SupportTicketDto> items, string format)
    {
        if (string.Equals(format, "json", StringComparison.OrdinalIgnoreCase))
        {
            return Ok(items);
        }

        var sb = new StringBuilder();
        sb.AppendLine("Id,Code,RequesterName,RequesterEmail,Category,Subject,Status,Priority,AssignedUserId,CreatedAt,UpdatedAt,ResolvedAt");
        foreach (var item in items)
        {
            sb.AppendLine(string.Join(',', new[]
            {
                EscapeCsv(item.Id.ToString(CultureInfo.InvariantCulture)),
                EscapeCsv(item.Code),
                EscapeCsv(item.RequesterName),
                EscapeCsv(item.RequesterEmail),
                EscapeCsv(item.CategoryName),
                EscapeCsv(item.Subject),
                EscapeCsv(item.Status),
                EscapeCsv(item.Priority),
                EscapeCsv(item.AssignedUserIdFromAuth?.ToString(CultureInfo.InvariantCulture)),
                EscapeCsv(item.CreatedAt.ToString("O", CultureInfo.InvariantCulture)),
                EscapeCsv(item.UpdatedAt?.ToString("O", CultureInfo.InvariantCulture)),
                EscapeCsv(item.ResolvedAt?.ToString("O", CultureInfo.InvariantCulture))
            }));
        }
        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv; charset=utf-8", "support-tickets.csv");
    }

    private IActionResult ExportFeedbacks(IReadOnlyList<FeedbackDto> items, string format)
    {
        if (string.Equals(format, "json", StringComparison.OrdinalIgnoreCase))
        {
            return Ok(items);
        }

        var sb = new StringBuilder();
        sb.AppendLine("Id,Code,Title,Module,Type,Rating,Priority,Status,SenderName,SenderEmail,AssignedUserId,RelatedTicketId,CreatedAt,UpdatedAt,HandledAt");
        foreach (var item in items)
        {
            sb.AppendLine(string.Join(',', new[]
            {
                EscapeCsv(item.Id.ToString(CultureInfo.InvariantCulture)),
                EscapeCsv(item.Code),
                EscapeCsv(item.Title),
                EscapeCsv(item.Module),
                EscapeCsv(item.Type),
                EscapeCsv(item.Rating?.ToString(CultureInfo.InvariantCulture)),
                EscapeCsv(item.Priority),
                EscapeCsv(item.Status),
                EscapeCsv(item.SenderName),
                EscapeCsv(item.SenderEmail),
                EscapeCsv(item.AssignedUserIdFromAuth?.ToString(CultureInfo.InvariantCulture)),
                EscapeCsv(item.RelatedTicketId?.ToString(CultureInfo.InvariantCulture)),
                EscapeCsv(item.CreatedAt.ToString("O", CultureInfo.InvariantCulture)),
                EscapeCsv(item.UpdatedAt?.ToString("O", CultureInfo.InvariantCulture)),
                EscapeCsv(item.HandledAt?.ToString("O", CultureInfo.InvariantCulture))
            }));
        }
        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv; charset=utf-8", "support-feedbacks.csv");
    }

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var escaped = value.Replace("\"", "\"\"");
        return $"\"{escaped}\"";
    }

    private async Task<IReadOnlyList<SupportAttachmentDto>> UploadAttachmentsAsync(
        SupportTicketDto ticket,
        IReadOnlyCollection<IFormFile>? files,
        long? messageId,
        string? uploadedByName,
        string? uploadedByEmail,
        CancellationToken cancellationToken)
    {
        if (files == null || files.Count == 0)
        {
            return Array.Empty<SupportAttachmentDto>();
        }

        if (!_cloudinaryStorage.IsConfigured)
        {
            throw new InvalidOperationException("Cloudinary is not configured for support attachments.");
        }

        var attachments = new List<SupportAttachmentDto>();
        foreach (var file in files.Where(file => file.Length > 0))
        {
            var uploaded = await _cloudinaryStorage.UploadTicketFileAsync(ticket, file, messageId, uploadedByName, uploadedByEmail, cancellationToken);
            attachments.Add(await _repository.AddAttachmentAsync(uploaded, cancellationToken));
        }

        return attachments;
    }

    private async Task TrySendTicketConfirmationAsync(
        SupportTicketDto ticket,
        IReadOnlyCollection<SupportAttachmentDto> attachments,
        CancellationToken cancellationToken)
    {
        try
        {
            await _supportEmailService.SendTicketConfirmationAsync(ticket, attachments, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send confirmation email for support ticket {TicketCode}.", ticket.Code);
        }
    }
}
