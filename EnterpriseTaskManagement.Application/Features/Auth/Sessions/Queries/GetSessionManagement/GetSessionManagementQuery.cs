
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Features.Auth.Sessions.Queries.GetSessionManagement;

[AuthorizePermission(PermissionConstants.Auth.ViewActiveSession)]
public sealed class GetSessionManagementQuery
    : IRequest<Result<GetSessionManagementResponse>>
{
    public string? Username { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;
}