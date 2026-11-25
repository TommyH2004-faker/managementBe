using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Employee.Queries.GetPendingAccounts;

[AuthorizePermission(PermissionConstants.Employee.Create)]
public sealed record GetPendingAccountsQuery
    : IRequest<Result<IReadOnlyList<PendingAccountResponseDto>>>;

public sealed class GetPendingAccountsQueryHandler
    : IRequestHandler<GetPendingAccountsQuery, Result<IReadOnlyList<PendingAccountResponseDto>>>
{
    private readonly IEmployeeProfileRepository _employeeRepository;

    public GetPendingAccountsQueryHandler(IEmployeeProfileRepository employeeRepository)
    {
        _employeeRepository = employeeRepository;
    }

    public async Task<Result<IReadOnlyList<PendingAccountResponseDto>>> Handle(
        GetPendingAccountsQuery request,
        CancellationToken cancellationToken)
    {
        var items = await _employeeRepository.GetPendingAccountsAsync(cancellationToken);
        return Result.Success(items);
    }
}

