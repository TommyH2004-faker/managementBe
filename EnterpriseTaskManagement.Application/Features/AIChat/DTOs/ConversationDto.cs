namespace EnterpriseTaskManagement.Application.Features.AIChat.DTOs;

/// <summary>
/// Thông tin tóm tắt cuộc trò chuyện.
/// </summary>
public sealed record ConversationDto(
    Guid Id,
    string Title,
    DateTime? LastMessageAt,
    DateTime CreatedAt,
    int MessageCount = 0,
    string? LastMessagePreview = null,
    string? LastMessageRole = null);

