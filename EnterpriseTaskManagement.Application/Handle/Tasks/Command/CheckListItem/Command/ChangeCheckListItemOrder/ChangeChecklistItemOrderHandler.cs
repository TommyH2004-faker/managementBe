using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.ChangeCheckListItemOrder;

public sealed class ChangeChecklistItemOrderHandler
    : IRequestHandler<
        ChangeChecklistItemOrderCommand,
        Result>
{
    private readonly IChecklistItemRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IChecklistRepository? _checklistRepository;
    private readonly ITaskItemRepository? _taskRepository;
    private readonly ICurrentUser? _currentUser;
    private readonly IProjectAccessService? _projectAccessService;

    public ChangeChecklistItemOrderHandler(
        IChecklistItemRepository repository,
        IUnitOfWork unitOfWork,
        IChecklistRepository? checklistRepository = null,
        ITaskItemRepository? taskRepository = null,
        ICurrentUser? currentUser = null,
        IProjectAccessService? projectAccessService = null)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _checklistRepository = checklistRepository;
        _taskRepository = taskRepository;
        _currentUser = currentUser;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result> Handle(
        ChangeChecklistItemOrderCommand request,
        CancellationToken cancellationToken)
    {
        var item = await _repository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (item is null || item.IsDeleted)
            return Result.Failure(CommonErrors.NotFound);

        if (_checklistRepository is not null)
        {
            var checklist = await _checklistRepository.GetByIdAsync(item.ChecklistId, cancellationToken);
            if (checklist is null || checklist.IsDeleted)
                return Result.Failure(CommonErrors.NotFound);

            var taskCheck = await ChecklistTaskGuard.EnsureTaskEditableAsync(
                _taskRepository,
                checklist.TaskId,
                cancellationToken,
                _currentUser,
                _projectAccessService);
            if (taskCheck.IsFailure)
                return Result.Failure(taskCheck.Error);
        }

        var result = item.ChangeOrder(
            request.OrderIndex);

        if (result.IsFailure)
            return result;

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}
