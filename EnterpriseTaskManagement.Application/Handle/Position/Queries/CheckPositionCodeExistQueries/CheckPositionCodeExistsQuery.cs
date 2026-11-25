using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;
using EnterpriseTaskManagement.Domain.Common.Results;

namespace EnterpriseTaskManagement.Application.Handle.Position.Queries.CheckPositionCodeExistQueries;

[AuthorizePermission(PermissionConstants.Position.View)]
public class CheckPositionCodeExistsQuery : IRequest<Result<bool>>
    {
        public string Code { get; set; } = default!;
        public Guid? ExcludeId { get; set; }
    }