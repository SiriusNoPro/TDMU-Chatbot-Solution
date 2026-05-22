namespace support_service.Models;

public record SupportCategoryDto(
    long Id,
    string Name,
    string? Description,
    long? HandlingUnitIdFromContent,
    string DefaultPriority,
    bool Active);

public record SupportTicketDto(
    long Id,
    string Code,
    long? RequesterIdFromAuth,
    string RequesterRoleScope,
    string? RequesterName,
    string? RequesterEmail,
    long CategoryId,
    string CategoryName,
    string Subject,
    string Description,
    string Status,
    string Priority,
    string? RelatedLocation,
    long? RelatedRoomIdFromMap,
    string? SourcePage,
    long? AssignedUnitIdFromContent,
    long? AssignedUserIdFromAuth,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateTime? ResolvedAt);

public record SupportMessageDto(
    long Id,
    long TicketId,
    long? SenderIdFromAuth,
    string? SenderDisplayName,
    string? SenderEmail,
    string Content,
    bool InternalNote,
    DateTime CreatedAt);

public record SupportAttachmentDto(
    long Id,
    long TicketId,
    long? MessageId,
    string PublicId,
    string SecureUrl,
    string ResourceType,
    string? Format,
    string OriginalFilename,
    string? ContentType,
    long Bytes,
    string FolderPath,
    string? UploadedByName,
    string? UploadedByEmail,
    DateTime CreatedAt);

public sealed class CreateSupportTicketRequest
{
    public long CategoryId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public long? RequesterIdFromAuth { get; set; }
    public string? RequesterRoleScope { get; set; }
    public string? RequesterName { get; set; }
    public string? RequesterEmail { get; set; }
    public string? Priority { get; set; }
    public string? RelatedLocation { get; set; }
    public long? RelatedRoomIdFromMap { get; set; }
    public string? SourcePage { get; set; }
    public long? AssignedUnitIdFromContent { get; set; }
    public long? AssignedUserIdFromAuth { get; set; }
}

public sealed class CreateSupportMessageRequest
{
    public long? SenderIdFromAuth { get; set; }
    public string? SenderDisplayName { get; set; }
    public string? SenderEmail { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool InternalNote { get; set; }
}

public sealed class CreateSupportTicketWithFilesRequest
{
    public long CategoryId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public long? RequesterIdFromAuth { get; set; }
    public string? RequesterRoleScope { get; set; }
    public string? RequesterName { get; set; }
    public string? RequesterEmail { get; set; }
    public string? Priority { get; set; }
    public string? RelatedLocation { get; set; }
    public long? RelatedRoomIdFromMap { get; set; }
    public string? SourcePage { get; set; }
    public long? AssignedUnitIdFromContent { get; set; }
    public long? AssignedUserIdFromAuth { get; set; }
    public List<IFormFile> Files { get; set; } = [];
}

public sealed class CreateSupportMessageWithFilesRequest
{
    public long? SenderIdFromAuth { get; set; }
    public string? SenderDisplayName { get; set; }
    public string? SenderEmail { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool InternalNote { get; set; }
    public List<IFormFile> Files { get; set; } = [];
}

public sealed class UpdateSupportTicketRequest
{
    public string? Status { get; set; }
    public string? Priority { get; set; }
    public long? AssignedUnitIdFromContent { get; set; }
    public long? AssignedUserIdFromAuth { get; set; }
    public string? ResolutionNote { get; set; }
    public string? StatusReason { get; set; }
    public long? ActorIdFromAuth { get; set; }
    public string? ActorName { get; set; }
}

public sealed class UpsertSupportCategoryRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public long? HandlingUnitIdFromContent { get; set; }
    public string? DefaultPriority { get; set; }
    public bool Active { get; set; } = true;
    public long? CreatorIdFromAuth { get; set; }
}

public record SupportTicketStatsDto(
    int Total,
    int New,
    int InProgress,
    int Urgent,
    int Resolved,
    int Closed,
    int Cancelled,
    int Unassigned);

public record FeedbackDto(
    long Id,
    string Code,
    string Title,
    string Content,
    string Module,
    string Type,
    decimal? Rating,
    string Priority,
    string Status,
    long? SenderIdFromAuth,
    string? SenderName,
    string? SenderEmail,
    long? AssignedUserIdFromAuth,
    long? RelatedTicketId,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateTime? HandledAt);

public record FeedbackLogDto(
    long Id,
    long FeedbackId,
    long? ActorIdFromAuth,
    string? ActorName,
    string Action,
    string? Content,
    DateTime CreatedAt);

public sealed class CreateFeedbackRequest
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? Module { get; set; }
    public string? Type { get; set; }
    public decimal? Rating { get; set; }
    public string? Priority { get; set; }
    public long? SenderIdFromAuth { get; set; }
    public string? SenderName { get; set; }
    public string? SenderEmail { get; set; }
    public long? AssignedUserIdFromAuth { get; set; }
    public long? RelatedTicketId { get; set; }
}

public sealed class UpdateFeedbackRequest
{
    public string? Status { get; set; }
    public string? Priority { get; set; }
    public long? AssignedUserIdFromAuth { get; set; }
    public string? AdminNote { get; set; }
    public long? ActorIdFromAuth { get; set; }
    public string? ActorName { get; set; }
}

public sealed class FeedbackLogRequest
{
    public long? ActorIdFromAuth { get; set; }
    public string? ActorName { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? Content { get; set; }
}

public record FeedbackStatsDto(
    int Total,
    int New,
    int Pending,
    int Responded,
    int Negative,
    int BugReports,
    int FeatureRequests,
    decimal? AverageRating);

public record TicketLogDto(
    long Id,
    long TicketId,
    long? ActorIdFromAuth,
    string? ActorName,
    string Action,
    string? Content,
    DateTime CreatedAt);

public sealed class TicketLogRequest
{
    public long? ActorIdFromAuth { get; set; }
    public string? ActorName { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? Content { get; set; }
}

public sealed class AdminAssignTicketRequest
{
    public long AssignedUserId { get; set; }
    public long? AssignedUnitIdFromContent { get; set; }
    public string? Note { get; set; }
}

public sealed class AdminUpdateTicketStatusRequest
{
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
}

public sealed class AdminUpdateTicketPriorityRequest
{
    public string Priority { get; set; } = string.Empty;
    public string? Note { get; set; }
}

public sealed class AdminCloseTicketRequest
{
    public string? ResolutionNote { get; set; }
}

public sealed class AdminUpdateFeedbackStatusRequest
{
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
}

public sealed class TicketWorkflowRequest
{
    public string? Status { get; set; }
    public string? Priority { get; set; }
    public long? AssignedUnitIdFromContent { get; set; }
    public long? AssignedUserIdFromAuth { get; set; }
    public string? Note { get; set; }
    public string? ResolutionNote { get; set; }
    public bool InternalNote { get; set; } = true;
}

public sealed class TicketReplyRequest
{
    public string Content { get; set; } = string.Empty;
    public bool InternalNote { get; set; }
}

public sealed class FeedbackWorkflowRequest
{
    public string? Status { get; set; }
    public string? Priority { get; set; }
    public long? AssignedUserIdFromAuth { get; set; }
    public string? Note { get; set; }
}

public sealed class FeedbackReplyRequest
{
    public string Content { get; set; } = string.Empty;
}

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int Total);

public record SupportReportSummaryDto(
    SupportTicketStatsDto TicketStats,
    FeedbackStatsDto FeedbackStats,
    int TotalCategories,
    int ActiveCategories,
    int TicketsWithAttachments,
    int FeedbackLinkedToTickets);
