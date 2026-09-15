using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Handle.Position.Command.DeletePosition;
public class DeletePositionHandle : IRequestHandler<DeletePositionCommand, Result>
{
    private readonly IPositionRepository _positionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<DeletePositionHandle> _logger;

    public DeletePositionHandle(
        IPositionRepository positionRepository,
        IUnitOfWork unitOfWork,
        ILogger<DeletePositionHandle> logger)
    {
        _positionRepository = positionRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(DeletePositionCommand request, CancellationToken cancellationToken)
    {
       var position = await _positionRepository.GetByIdAsync(request.Id, cancellationToken);
        if (position == null)
        {
            _logger.LogWarning($"Position with ID '{request.Id}' not found");
            return Result.Failure(PositionErrors.NotFound);
        }

        var employeeCount = await _positionRepository.GetEmployeeCountAsync(request.Id, cancellationToken);
        if (employeeCount > 0)
        {
            _logger.LogWarning($"Cannot delete position '{position.Name}' because it has {employeeCount} associated employees");
            return Result.Failure(PositionErrors.HasAssociatedEmployees);
        }

        _positionRepository.Delete(position);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation($"Position '{position.Name}' deleted successfully");

        return Result.Success();
          
    }
}