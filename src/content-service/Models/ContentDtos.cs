namespace content_service.Models;

public record OrganizationDto(
    long Id,
    string? Code,
    string Name,
    string Type,
    string? Description,
    string? Office,
    string? Phone,
    string? Email,
    string? Website,
    string? Hours);

public record ContentPageDto(
    long Id,
    string Slug,
    string Title,
    string? Summary,
    string? Markdown,
    string Group,
    string Visibility,
    string Status,
    DateTime? PublishFrom,
    DateTime? PublishTo);

public record FaqCategoryDto(
    int Id,
    string Name,
    string ModuleCode,
    string? Description,
    int SortOrder);

public record FaqDto(
    long Id,
    int? CategoryId,
    string Question,
    string Answer,
    string ModuleCode,
    string Visibility,
    int SortOrder);

public record ProcedureCategoryDto(
    int Id,
    string Name,
    string? Description,
    int SortOrder);

public record ProcedureDto(
    long Id,
    int? CategoryId,
    string? Code,
    string Name,
    string? ShortDescription,
    string? DetailSteps,
    string? RequiredDocuments,
    long? HandlingUnitId,
    string? Location,
    string? OnlineUrl,
    string Visibility);

public record AdmissionChecklistDto(
    long Id,
    string Name,
    string? Year,
    string? Audience,
    string? Description);

public record AdmissionStepDto(
    long Id,
    long ChecklistId,
    string Name,
    string? Description,
    string? RequiredDocuments,
    string? Location,
    long? UnitId,
    int SortOrder,
    bool Required);

public record AdmissionScheduleDto(
    long Id,
    string Title,
    DateTime StartTime,
    DateTime? EndTime,
    string? Location,
    string? Note);

public record TuitionPolicyDto(
    long Id,
    string Title,
    string? Year,
    string? ProgramName,
    string? FeeContent,
    DateTime? PaymentDeadline,
    string? Note);

public record PaymentMethodDto(
    long Id,
    string Name,
    string? Provider,
    string? Instruction,
    string? SupportUrl);

public record ContentMediaDto(
    long Id,
    string EntityType,
    long? EntityId,
    string? Category,
    string DisplayName,
    string OriginalName,
    string? ContentType,
    long SizeBytes,
    string PublicId,
    string? Folder,
    string Url,
    string? PreviewUrl,
    string? ResourceType,
    string? MetadataJson,
    long? CreatorIdFromAuth,
    bool Active,
    DateTime CreatedAt);

public record ContentAuditLogDto(
    long Id,
    string EntityType,
    long? EntityId,
    string Action,
    string? Description,
    string? OldDataJson,
    string? NewDataJson,
    long? ActorUserId,
    string? ActorName,
    string? IpAddress,
    string? UserAgent,
    DateTime CreatedAt);

public record ContentVersionDto(
    long Id,
    string EntityType,
    long EntityId,
    int VersionNumber,
    string Action,
    string? Note,
    string DataJson,
    long? CreatorIdFromAuth,
    DateTime CreatedAt);

public record ContentStatsDto(
    int Organizations,
    int Pages,
    int FaqCategories,
    int Faqs,
    int ProcedureCategories,
    int Procedures,
    int AdmissionChecklists,
    int AdmissionSteps,
    int AdmissionSchedules,
    int TuitionPolicies,
    int PaymentMethods,
    int MediaAssets,
    int AuditLogs,
    int Versions);

public record ContentPageWorkflowRequest(
    string Action,
    DateTime? PublishFrom,
    DateTime? PublishTo,
    long? ApproverIdFromAuth,
    string? Note);

public record UpsertOrganizationRequest(
    string? Code,
    string Name,
    string Type,
    string? Description,
    string? Office,
    string? Phone,
    string? Email,
    string? Website,
    string? Hours,
    bool Public,
    long? CreatorIdFromAuth,
    long? UpdaterIdFromAuth);

public record UpsertContentPageRequest(
    string Slug,
    string Title,
    string? Summary,
    string? Markdown,
    string Group,
    string? Visibility,
    string? Status,
    DateTime? PublishFrom,
    DateTime? PublishTo,
    long? CreatorIdFromAuth,
    long? ApproverIdFromAuth);

public record UpsertFaqCategoryRequest(
    string Name,
    string ModuleCode,
    string? Description,
    int SortOrder,
    long? CreatorIdFromAuth);

public record UpsertFaqRequest(
    int? CategoryId,
    string Question,
    string Answer,
    string ModuleCode,
    string? Visibility,
    int SortOrder,
    long? CreatorIdFromAuth,
    long? ApproverIdFromAuth);

public record UpsertProcedureCategoryRequest(
    string Name,
    string? Description,
    int SortOrder,
    long? CreatorIdFromAuth);

public record UpsertProcedureRequest(
    int? CategoryId,
    string? Code,
    string Name,
    string? ShortDescription,
    string? DetailSteps,
    string? RequiredDocuments,
    long? HandlingUnitId,
    string? Location,
    string? OnlineUrl,
    string? Visibility,
    long? CreatorIdFromAuth,
    long? ApproverIdFromAuth);

public record UpsertAdmissionChecklistRequest(
    string Name,
    string? Year,
    string? Audience,
    string? Description,
    long? CreatorIdFromAuth);

public record UpsertAdmissionStepRequest(
    long ChecklistId,
    string Name,
    string? Description,
    string? RequiredDocuments,
    string? Location,
    long? UnitId,
    int SortOrder,
    bool Required,
    long? CreatorIdFromAuth);

public record UpsertAdmissionScheduleRequest(
    string Title,
    DateTime StartTime,
    DateTime? EndTime,
    string? Location,
    string? Note,
    long? CreatorIdFromAuth);

public record UpsertTuitionPolicyRequest(
    string Title,
    string? Year,
    string? ProgramName,
    string? FeeContent,
    DateTime? PaymentDeadline,
    string? Note,
    long? CreatorIdFromAuth);

public record UpsertPaymentMethodRequest(
    string Name,
    string? Provider,
    string? Instruction,
    string? SupportUrl,
    long? CreatorIdFromAuth);
