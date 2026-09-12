using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Position.Queries.GetPositionByCode;
    /// <summary>
    /// Query: Lấy chức vụ theo Code
    /// </summary>
    public class GetPositionByCodeQuery : IRequest<Result<PositionResponseDto>>
    {
        public string Code { get; set; } = default!;
    }
