namespace EnterpriseTaskManagement.Application.Features.AIChat.DTOs;

/// <summary>
/// Kết quả trả về sau khi trợ lý AI xử lý câu hỏi.
/// </summary>
public sealed record SendMessageResponse(
    Guid ConversationId,
    Guid MessageId,
    string Answer,
    string AnswerType,
    List<ChatSourceDto>? Sources,
    DateTime CreatedAt,
    string? ConversationTitle = null);

