namespace EnterpriseTaskManagement.Application.Features.AIChat.DTOs;

/// <summary>
/// Chi tiết một tin nhắn trong cuộc trò chuyện.
/// </summary>
public sealed record ChatMessageDto(
    Guid Id,
    string Role,
    string Content,
    List<ChatSourceDto>? Sources,
    DateTime CreatedAt);

