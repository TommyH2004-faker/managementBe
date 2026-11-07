using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Queries.GetConversations;

public sealed class GetConversationsQueryHandler : IRequestHandler<GetConversationsQuery, Result<List<ConversationDto>>>
{
    private readonly IAIConversationRepository _repository;
    private readonly ICurrentUser _currentUser;

    public GetConversationsQueryHandler(
        IAIConversationRepository repository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<Result<List<ConversationDto>>> Handle(GetConversationsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId == null || _currentUser.UserId == Guid.Empty)
        {
            return Result.Failure<List<ConversationDto>>(CommonErrors.Unauthorized);
        }

        var conversations = await _repository.GetByUserIdAsync(_currentUser.UserId.Value, cancellationToken);

        var result = conversations
            .Select(c => new ConversationDto(c.Id, c.Title, c.LastMessageAt, c.CreatedAt))
            .ToList();

        return Result.Success(result);
    }
}

