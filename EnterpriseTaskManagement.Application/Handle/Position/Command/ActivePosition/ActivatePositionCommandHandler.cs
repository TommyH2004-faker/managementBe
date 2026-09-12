using MediatR;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Application.Repositories;
using Microsoft.Extensions.Logging;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Application.Handle.Position.Command.ActivePosition;

namespace EnterpriseTaskManagement.Application.Handle.Position.Command.ActivePosition;
public class ActivatePositionCommandHandler : IRequestHandler<ActivatePositionCommand, Result>
    {
        private readonly IPositionRepository _positionRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<ActivatePositionCommandHandler> _logger;
 
        public ActivatePositionCommandHandler(
            IPositionRepository positionRepository,
            IUnitOfWork unitOfWork,
            ILogger<ActivatePositionCommandHandler> logger)
        {
            _positionRepository = positionRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }
 
        public async Task<Result> Handle(ActivatePositionCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var position = await _positionRepository.GetByIdAsync(request.Id, cancellationToken);
                if (position == null)
                {
                    _logger.LogWarning($"Position with ID '{request.Id}' not found");
                    return Result.Failure(
                        PositionErrors.NotFound);
                }
 
                var activateResult = position.Activate();
                if (activateResult.IsFailure)
                    return activateResult;
 
                _positionRepository.Update(position);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
 
                _logger.LogInformation($"Position '{position.Name}' activated successfully");
 
                return Result.Success();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error activating position: {ex.Message}");
                return Result.Failure(CommonErrors.InternalServerError);
            }
        }
    }