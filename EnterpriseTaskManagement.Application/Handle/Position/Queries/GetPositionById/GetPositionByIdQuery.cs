using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Application.DTOs;
namespace EnterpriseTaskManagement.Application.Handle.Position.Queries.GetPositionById;

[AuthorizePermission(PermissionConstants.Position.View)]
public class GetPositionByIdQuery : IRequest<Result<PositionResponseDto>>
    {
        public Guid Id { get; set; }
    }