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
    DateTime UploadedAt
);