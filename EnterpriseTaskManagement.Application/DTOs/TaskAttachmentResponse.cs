namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record TaskAttachmentResponse(
    Guid Id,
    Guid TaskId,
    string FileName,
    string OriginalFileName,
    string FileUrl,
    string ContentType,
    long FileSize,
    Guid UploadedBy,
    DateTime UploadedAt,
    string? TaskTitle = null,
    Guid? ProjectId = null,
    string? ProjectName = null,
    string? UploadedByName = null
);