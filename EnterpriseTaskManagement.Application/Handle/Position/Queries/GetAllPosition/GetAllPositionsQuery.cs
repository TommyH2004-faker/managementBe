using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;

namespace EnterpriseTaskManagement.Application.Handle.Position.Queries.GetAllPosition;

[AuthorizePermission(PermissionConstants.Position.View)]
public class GetAllPositionsQuery : IRequest<Result<IEnumerable<PositionResponseDto>>>
    {
        public bool IncludeInactive { get; set; } = false;
    }