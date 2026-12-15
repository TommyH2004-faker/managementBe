using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.UpdateCheckList;

public sealed class UpdateChecklistHandler
    : IRequestHandler<UpdateChecklistCommand, Result>
{
    private readonly IChecklistRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITaskItemRepository? _taskRepository;
    private readonly ICurrentUser? _currentUser;
    private readonly IProjectAccessService? _projectAccessService;

    public UpdateChecklistHandler(
        IChecklistRepository repository,
        IUnitOfWork unitOfWork,
        ITaskItemRepository? taskRepository = null,
        ICurrentUser? currentUser = null,
        IProjectAccessService? projectAccessService = null)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _taskRepository = taskRepository;
        _currentUser = currentUser;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result> Handle(
        UpdateChecklistCommand request,
        CancellationToken cancellationToken)
    {
        var checklist = await _repository.GetByIdAsync(
            request.Id,
            cancellationToken);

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

        var result = checklist.Rename(request.Title);

        if (result.IsFailure)
            return result;

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}
