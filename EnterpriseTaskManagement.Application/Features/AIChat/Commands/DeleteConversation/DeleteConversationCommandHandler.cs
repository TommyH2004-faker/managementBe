using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.AIChat.Commands.DeleteConversation;

public sealed class DeleteConversationCommandHandler : IRequestHandler<DeleteConversationCommand, Result>
{
    private readonly IAIConversationRepository _repository;
    private readonly ICurrentUser _currentUser;

    public DeleteConversationCommandHandler(
        IAIConversationRepository repository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<Result> Handle(DeleteConversationCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId == null || _currentUser.UserId == Guid.Empty)
        {
            return Result.Failure(CommonErrors.Unauthorized);
        }

        var conversation = await _repository.GetByIdAsync(request.ConversationId, cancellationToken);
        if (conversation == null)
        {
            return Result.Failure(CommonErrors.NotFound);
        }

        if (conversation.UserId != _currentUser.UserId.Value)
        {
            return Result.Failure(CommonErrors.Forbidden);
        }

        conversation.Deactivate();
        await _repository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

