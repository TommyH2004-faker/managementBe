namespace EnterpriseTaskManagement.Application.Features.AIChat.DTOs;

/// <summary>
/// Nguồn tài liệu tham chiếu được trích xuất từ SQL hoặc Vector search.
/// </summary>
public sealed record ChatSourceDto(
    string SourceType,
    Guid SourceId,
    string Title,
    string? Description = null,
    string? Url = null);

