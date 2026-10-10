namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record ReplyPreviewItem(
    Guid Id,
    Guid SenderId,
    string? Content,
    bool IsDeleted)
{
    public string? SenderName { get; init; }
}