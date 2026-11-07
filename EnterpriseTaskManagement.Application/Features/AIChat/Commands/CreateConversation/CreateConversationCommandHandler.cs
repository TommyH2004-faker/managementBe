using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.AI;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Commands.CreateConversation;

public sealed class CreateConversationCommandHandler : IRequestHandler<CreateConversationCommand, Result<ConversationDto>>
{
    private readonly IAIConversationRepository _repository;
    private readonly ICurrentUser _currentUser;

    public CreateConversationCommandHandler(
        IAIConversationRepository repository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<Result<ConversationDto>> Handle(
        CreateConversationCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId == null || _currentUser.UserId == Guid.Empty)
        {
            return Result.Failure<ConversationDto>(CommonErrors.Unauthorized);
        }

        var createResult = AIConversation.Create(_currentUser.UserId.Value, request.Title);
        if (createResult.IsFailure)
        {
            return Result.Failure<ConversationDto>(createResult.Error);
        }

        var conversation = createResult.Value!;
        await _repository.AddAsync(conversation, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        var dto = new ConversationDto(
            conversation.Id,
            conversation.Title,
            conversation.LastMessageAt,
            conversation.CreatedAt);

        return Result.Success(dto);
    }
}

