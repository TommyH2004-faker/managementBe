namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record UpdateConversationRequest(
    string? Name,
    string? Description,
    string? AvatarUrl);
