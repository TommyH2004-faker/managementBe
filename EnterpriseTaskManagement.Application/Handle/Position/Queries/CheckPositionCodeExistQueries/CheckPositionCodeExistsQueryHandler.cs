using EnterpriseTaskManagement.Application.Handle.Position.Queries.CheckPositionCodeExistQueries;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
using Microsoft.Extensions.Logging;

public class CheckPositionCodeExistsQueryHandler : IRequestHandler<CheckPositionCodeExistsQuery, Result<bool>>
    {
        private readonly IPositionRepository _positionRepository;
        private readonly ILogger<CheckPositionCodeExistsQueryHandler> _logger;
 
        public CheckPositionCodeExistsQueryHandler(
            IPositionRepository positionRepository,
            ILogger<CheckPositionCodeExistsQueryHandler> logger)
        {
            _positionRepository = positionRepository;
            _logger = logger;
        }
 
        public async Task<Result<bool>> Handle(
            CheckPositionCodeExistsQuery request,
            CancellationToken cancellationToken)
        {
            try
            {
                var exists = await _positionRepository.CodeExistsAsync(
                    request.Code,
                    request.ExcludeId,
                    cancellationToken);
 
                return Result.Success(exists);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error checking position code: {ex.Message}");
                return Result.Failure<bool>(CommonErrors.InternalServerError);
            }
        }
    }