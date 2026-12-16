using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Handle.Department;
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
    private readonly ICurrentUser? _currentUser;
    private readonly IUserRepository? _userRepository;
    private readonly IDepartmentRepository? _departmentRepository;
    private readonly IDepartmentMemberRepository? _departmentMemberRepository;

    public GetPendingAccountsQueryHandler(
        IEmployeeProfileRepository employeeRepository,
        ICurrentUser? currentUser = null,
        IUserRepository? userRepository = null,
        IDepartmentRepository? departmentRepository = null,
        IDepartmentMemberRepository? departmentMemberRepository = null)
    {
        _employeeRepository = employeeRepository;
        _currentUser = currentUser;
        _userRepository = userRepository;
        _departmentRepository = departmentRepository;
        _departmentMemberRepository = departmentMemberRepository;
    }

    public async Task<Result<IReadOnlyList<PendingAccountResponseDto>>> Handle(
        GetPendingAccountsQuery request,
        CancellationToken cancellationToken)
    {
        var items = await _employeeRepository.GetPendingAccountsAsync(cancellationToken);

        if (_currentUser is not null && !_currentUser.IsAdmin)
        {
            var scope = await DepartmentManagerSyncHelper.ResolveEmployeeManagementScopeAsync(
                _currentUser,
                _userRepository,
                _departmentRepository,
                _departmentMemberRepository,
                _employeeRepository,
                cancellationToken,
                allowUpdatePermissionAsFullAccess: false);

            if (!scope.HasFullAccess)
            {
                items = items
                    .Where(item =>
                        item.RequestedDepartmentId.HasValue &&
                        scope.ManagedDepartmentIds.Contains(item.RequestedDepartmentId.Value))
                    .ToList();
            }
        }

        return Result.Success(items);
    }
}

