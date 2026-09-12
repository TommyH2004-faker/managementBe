namespace EnterpriseTaskManagement.Application.DTOs;
public class ProjectAttachmentResponse
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public string FileName { get; set; } = default!;
    public string OriginalFileName { get; set; } = default!;
    public string FileUrl { get; set; } = default!;
    public string ContentType { get; set; } = default!;
    public long FileSize { get; set; }
    public Guid UploadedBy { get; set; }
    public string UploadedByName { get; set; } = default!;
    public DateTime UploadedAt { get; set; }
    public bool IsDeleted { get; set; }
}
 
public class UploadProjectAttachmentRequest
{
    public Guid ProjectId { get; set; }
    public string FileName { get; set; } = default!;
    public string ContentType { get; set; } = default!;
    public Stream FileStream { get; set; } = Stream.Null;
}
 
public class ProjectAttachmentFilterRequest
{
    public Guid ProjectId { get; set; }
    public bool IncludeDeleted { get; set; } = false;
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}