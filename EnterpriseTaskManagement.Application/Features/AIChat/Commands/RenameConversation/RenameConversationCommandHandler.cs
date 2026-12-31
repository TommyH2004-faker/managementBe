using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Commands.RenameConversation;

public sealed class RenameConversationCommandHandler
    : IRequestHandler<RenameConversationCommand, Result<ConversationDto>>
{
    private readonly IAIConversationRepository _repository;
    private readonly ICurrentUser _currentUser;

    public RenameConversationCommandHandler(
        IAIConversationRepository repository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<Result<ConversationDto>> Handle(
        RenameConversationCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId == null || _currentUser.UserId == Guid.Empty)
        {
            return Result.Failure<ConversationDto>(CommonErrors.Unauthorized);
        }

        var normalizedTitle = request.Title?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedTitle) || normalizedTitle.Length > 120)
        {
            return Result.Failure<ConversationDto>(new Error(
                "AIChat.InvalidTitle",
                "Tiêu đề cuộc trò chuyện phải từ 1 đến 120 ký tự.",
                ErrorType.Validation));
        }

        var conversation = await _repository.GetByIdAsync(request.ConversationId, cancellationToken);
        if (conversation == null)
        {
            return Result.Failure<ConversationDto>(CommonErrors.NotFound);
        }

        if (conversation.UserId != _currentUser.UserId.Value)
        {
            return Result.Failure<ConversationDto>(CommonErrors.Forbidden);
        }

        var updateResult = conversation.UpdateTitle(normalizedTitle);
        if (updateResult.IsFailure)
        {
            return Result.Failure<ConversationDto>(updateResult.Error);
        }

        await _repository.SaveChangesAsync(cancellationToken);

        return Result.Success(new ConversationDto(
            conversation.Id,
            conversation.Title,
            conversation.LastMessageAt,
            conversation.CreatedAt));
    }
}
