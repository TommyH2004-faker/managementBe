using MediatR;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Application.DTOs;
namespace EnterpriseTaskManagement.Application.Handle.Position.Queries.GetPositionById;
public class GetPositionByIdQuery : IRequest<Result<PositionResponseDto>>
    {
        public Guid Id { get; set; }
    }