namespace EnterpriseTaskManagement.Application.DTOs;
public sealed record TaskAttachmentListItemResponse(
    Guid Id,
    string OriginalFileName,
    string ContentType,
    long FileSize,
    Guid TaskId,
    string TaskTitle,
    Guid UploadedBy,
    string UploadedByName,
    DateTime UploadedAt);
 