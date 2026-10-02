// using EnterpriseTaskManagement.Application.Repositories;
// using EnterpriseTaskManagement.Domain.Common.Results;
// using EnterpriseTaskManagement.Domain.Common.Results.Errors;
// using MediatR;

// namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;

// public sealed class MoveTaskCommandHandler
//     : IRequestHandler<MoveTaskCommand, Result>
// {
//     private readonly ITaskItemRepository _taskItemRepository;
//     private readonly IUnitOfWork _unitOfWork;

//     public MoveTaskCommandHandler(
//         ITaskItemRepository taskItemRepository,
//         IUnitOfWork unitOfWork)
//     {
//         _taskItemRepository = taskItemRepository;
//         _unitOfWork = unitOfWork;
//     }

//     public async Task<Result> Handle(
//         MoveTaskCommand request,
//         CancellationToken cancellationToken)
//     {
//         if (request.TaskId == Guid.Empty ||
//             request.ColumnId == Guid.Empty ||
//             request.Position < 0)
//         {
//             return Result.Failure(
//                 CommonErrors.Validation);
//         }

//         var task = await _taskItemRepository.ReorderAsync(
//             request.ColumnId,
//             request.TaskId,
//             request.Position,
//             cancellationToken);

//         if (task is null)
//         {
//             return Result.Failure(
//                 CommonErrors.NotFound);
//         }

//         await _unitOfWork.SaveChangesAsync(
//             cancellationToken);

//         return Result.Success();
//     }
// }
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;

public sealed class MoveTaskCommandHandler
    : IRequestHandler<MoveTaskCommand, Result>
{
   private readonly ITaskItemRepository _taskItemRepository;
    private readonly IKanbanColumnRepository _columnRepository;   // sửa kiểu ở đây
    private readonly IUnitOfWork _unitOfWork;

    public MoveTaskCommandHandler(
        ITaskItemRepository taskItemRepository,
        IKanbanColumnRepository columnRepository,
        IUnitOfWork unitOfWork)
    {
        _taskItemRepository = taskItemRepository;
        _columnRepository = columnRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        MoveTaskCommand request,
        CancellationToken cancellationToken)
    {
        if (request.TaskId == Guid.Empty ||
            request.ColumnId == Guid.Empty ||
            request.Position < 0)
        {
            return Result.Failure(CommonErrors.Validation);
        }

        var column = await _columnRepository.GetByIdAsync(
            request.ColumnId,
            cancellationToken);

        if (column is null)
        {
            return Result.Failure(CommonErrors.NotFound);
        }

        // Map ColumnType -> TaskStatus (đổi tên enum cho khớp thực tế)
        Domain.Enums.TaskManagementEnum.TaskStatus? newStatus = column.ColumnType switch
        {
            ColumnType.Todo       => Domain.Enums.TaskManagementEnum.TaskStatus.Todo,
            ColumnType.InProgress => Domain.Enums.TaskManagementEnum.TaskStatus.InProgress,
            ColumnType.Review     => Domain.Enums.TaskManagementEnum.TaskStatus.Review,
            ColumnType.Done       => Domain.Enums.TaskManagementEnum.TaskStatus.Done,
            _                     => null // Custom: giữ nguyên status
        };

        var task = await _taskItemRepository.ReorderAsync(
            request.ColumnId,
            request.TaskId,
            request.Position,
            newStatus,
            cancellationToken);

        if (task is null)
        {
            return Result.Failure(CommonErrors.NotFound);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}