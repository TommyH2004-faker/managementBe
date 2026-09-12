using MediatR;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;

namespace EnterpriseTaskManagement.Application.Handle.Position.Queries.GetAllPosition;
public class GetAllPositionsQuery : IRequest<Result<IEnumerable<PositionResponseDto>>>
    {
        public bool IncludeInactive { get; set; } = false;
    }