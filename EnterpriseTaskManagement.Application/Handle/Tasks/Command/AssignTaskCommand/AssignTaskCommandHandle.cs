using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.AssignTaskCommand;

public sealed class AssignTaskCommandHandler
    : IRequestHandler<AssignTaskCommand, Result>
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly ITaskAssignmentRepository _taskAssignmentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public AssignTaskCommandHandler(
        ITaskItemRepository taskItemRepository,
        ITaskAssignmentRepository taskAssignmentRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _taskItemRepository = taskItemRepository;
        _taskAssignmentRepository = taskAssignmentRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<Result> Handle(
        AssignTaskCommand request,
        CancellationToken cancellationToken)
    {
        if (request.TaskId == Guid.Empty)
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        var assignedBy = _currentUser.UserId;

        if (!assignedBy.HasValue ||
            assignedBy.Value == Guid.Empty)
        {
            return Result.Failure(
                CommonErrors.Unauthorized);
        }

        var task = await _taskItemRepository.GetByIdAsync(
            request.TaskId,
            cancellationToken);

        if (task is null)
        {
            return Result.Failure(
                CommonErrors.NotFound);
        }

        var employeeIds = request.EmployeeIds
            .Where(x => x != Guid.Empty)
            .Distinct()
            .ToHashSet();

        var assignments =
            await _taskAssignmentRepository.GetByTaskIdAsync(
                request.TaskId,
                cancellationToken);

        var activeAssignments = assignments
            .Where(x => x.IsActive)
            .ToList();

        // Hủy những assignment không còn
        foreach (var assignment in activeAssignments)
        {
            if (!employeeIds.Contains(
                    assignment.EmployeeId))
            {
                var result = assignment.Remove();

                if (result.IsFailure)
                    return result;
            }
        }

        // Tạo mới hoặc khôi phục assignment
        foreach (var employeeId in employeeIds)
        {
            var existingAssignment = assignments
                .FirstOrDefault(x =>
                    x.EmployeeId == employeeId);

            if (existingAssignment is null)
            {
                var createResult =
                    TaskAssignment.Create(
                        request.TaskId,
                        employeeId,
                        assignedBy.Value);

                if (createResult.IsFailure)
                    return Result.Failure(
                        createResult.Error);

                await _taskAssignmentRepository.AddAsync(
                    createResult.Value,
                    cancellationToken);
            }
            else if (!existingAssignment.IsActive)
            {
                var result = existingAssignment.Restore();

                if (result.IsFailure)
                    return result;
            }
        }

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}
