using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Communication;
using EnterpriseTaskManagement.Domain.Enums.CommunicationEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed class CreateGroupCommandHandler
    : ChatHandlerBase,
      IRequestHandler<CreateGroupCommand, Result<ConversationDetail>>
{
    private readonly IProjectRepository _projects;
    private readonly IDepartmentRepository _departments;
    private readonly IChatNotifier _notifier;

    public CreateGroupCommandHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IProjectRepository projects,
        IDepartmentRepository departments,
        IChatNotifier notifier)
        : base(chats, currentUser, unitOfWork)
    {
        _projects = projects;
        _departments = departments;
        _notifier = notifier;
    }

    public async Task<Result<ConversationDetail>> Handle(
        CreateGroupCommand request,
        CancellationToken cancellationToken)
    {
        if (UserId == Guid.Empty)
            return InvalidUser<ConversationDetail>();

        var memberIds = request.Request.MemberUserIds
            .Distinct()
            .ToList();

        foreach (var memberId in memberIds)
        {
            if (!await Chats.IsActiveUserAsync(memberId, cancellationToken))
                return Result.Failure<ConversationDetail>(ChatErrors.UsersNotFound);
        }

        if (request.Request.Type == ConversationType.Project)
        {
            if (!request.Request.ProjectId.HasValue ||
                !await _projects.ExistsAsync(request.Request.ProjectId.Value, cancellationToken))
            {
                return Result.Failure<ConversationDetail>(ChatErrors.InvalidScope);
            }

            if (await _projects.GetMemberAsync(request.Request.ProjectId.Value, UserId, cancellationToken) is null)
                return Result.Failure<ConversationDetail>(ChatErrors.NotAllowed);

            foreach (var memberId in memberIds)
            {
                if (await _projects.GetMemberAsync(request.Request.ProjectId.Value, memberId, cancellationToken) is null)
                    return Result.Failure<ConversationDetail>(ChatErrors.NotAllowed);
            }
        }

        if (request.Request.Type == ConversationType.Department &&
            (!request.Request.DepartmentId.HasValue ||
             await _departments.GetByIdAsync(request.Request.DepartmentId.Value, cancellationToken) is null))
        {
            return Result.Failure<ConversationDetail>(ChatErrors.InvalidScope);
        }

        var created = request.Request.Type switch
        {
            ConversationType.Group => Conversation.CreateGroup(request.Request.Name, UserId, memberIds),
            ConversationType.Project => Conversation.CreateProjectChat(request.Request.Name, UserId, memberIds, request.Request.ProjectId!.Value),
            ConversationType.Department => Conversation.CreateDepartmentChat(request.Request.Name, UserId, memberIds, request.Request.DepartmentId!.Value),
            _ => Result.Failure<Conversation>(ChatErrors.InvalidScope)
        };

        if (created.IsFailure)
            return Result.Failure<ConversationDetail>(created.Error);

        await Chats.AddConversationAsync(created.Value, cancellationToken);
        await UnitOfWork.SaveChangesAsync(cancellationToken);

        var allMembers = created.Value.Members
            .Where(m => m.IsActive)
            .Select(m => m.UserId)
            .ToList();
        await _notifier.ConversationUpdatedAsync(created.Value.Id, allMembers, "member_added", cancellationToken);

        return Result.Success(await ToDetailAsync(created.Value, UserId, cancellationToken));
    }
}
