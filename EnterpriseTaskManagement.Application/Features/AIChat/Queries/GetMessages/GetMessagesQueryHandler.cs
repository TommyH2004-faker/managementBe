using System.Text.Json;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.AIChat.DTOs;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Queries.GetMessages;

public sealed class GetMessagesQueryHandler : IRequestHandler<GetMessagesQuery, Result<List<ChatMessageDto>>>
{
    private readonly IAIConversationRepository _repository;
    private readonly ICurrentUser _currentUser;

    public GetMessagesQueryHandler(
        IAIConversationRepository repository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<Result<List<ChatMessageDto>>> Handle(GetMessagesQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId == null || _currentUser.UserId == Guid.Empty)
        {
            return Result.Failure<List<ChatMessageDto>>(CommonErrors.Unauthorized);
        }

        var conversation = await _repository.GetByIdAsync(request.ConversationId, cancellationToken);
        if (conversation == null)
        {
            return Result.Failure<List<ChatMessageDto>>(CommonErrors.NotFound);
        }

        if (conversation.UserId != _currentUser.UserId.Value)
        {
            return Result.Failure<List<ChatMessageDto>>(CommonErrors.Forbidden);
        }

        var messages = await _repository.GetMessagesAsync(request.ConversationId, limit: 100, cancellationToken);

        var dtos = messages.Select(m =>
        {
            List<ChatSourceDto>? sources = null;
            if (!string.IsNullOrWhiteSpace(m.Sources))
            {
                try
                {
                    sources = JsonSerializer.Deserialize<List<ChatSourceDto>>(m.Sources);
                }
                catch
                {
                    // ignored
                }
            }

            return new ChatMessageDto(
                m.Id,
                m.Role,
                m.Content,
                sources,
                m.CreatedAt);
        }).ToList();

        return Result.Success(dtos);
    }
}

