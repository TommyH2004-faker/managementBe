using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Position.Queries.GetPositionByCode;

[AuthorizePermission(PermissionConstants.Position.View)]
public class GetPositionByCodeQuery : IRequest<Result<PositionResponseDto>>
    {
        public string Code { get; set; } = default!;
    }
