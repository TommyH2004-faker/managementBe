using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Handle.Position.Queries.GetAllPosition;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
using Microsoft.Extensions.Logging;

public class GetAllPositionsQueryHandler : IRequestHandler<GetAllPositionsQuery, Result<IEnumerable<PositionResponseDto>>>
    {
        private readonly IPositionRepository _positionRepository;
        private readonly ILogger<GetAllPositionsQueryHandler> _logger;
 
        public GetAllPositionsQueryHandler(
            IPositionRepository positionRepository,
            ILogger<GetAllPositionsQueryHandler> logger)
        {
            _positionRepository = positionRepository;
            _logger = logger;
        }
 
        public async Task<Result<IEnumerable<PositionResponseDto>>> Handle(
            GetAllPositionsQuery request,
            CancellationToken cancellationToken)
        {
            try
            {
                var positions = await _positionRepository.GetAllAsync(
                    request.IncludeInactive,
                    cancellationToken);
 
                var dtos = positions.Select(p => new PositionResponseDto
                {
                    Id = p.Id,
                    Code = p.Code,
                    Name = p.Name,
                    Description = p.Description,
                    DepartmentId = p.DepartmentId,
                    DepartmentName = p.Department?.Name,
                    IsActive = p.IsActive,
                    CreatedDate = p.CreatedAt
                }).ToList();
 
                // Lấy employee count cho mỗi position
                foreach (var dto in dtos)
                {
                    var position = positions.First(p => p.Id == dto.Id);
                    dto.EmployeeCount = await _positionRepository.GetEmployeeCountAsync(position.Id, cancellationToken);
                }
 
                _logger.LogInformation($"Retrieved {dtos.Count} positions");
 
                return Result.Success<IEnumerable<PositionResponseDto>>(dtos);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error retrieving positions: {ex.Message}");
                return Result.Failure<IEnumerable<PositionResponseDto>>(CommonErrors.InternalServerError);
            }
        }
    }