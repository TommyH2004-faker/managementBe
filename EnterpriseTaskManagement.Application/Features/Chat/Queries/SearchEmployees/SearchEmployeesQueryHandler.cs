using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Handle.Department;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Chat;
public sealed class SearchEmployeesQueryHandler
    : ChatHandlerBase,
      IRequestHandler<SearchEmployeesQuery, Result<IReadOnlyList<EmployeeSearchItem>>>
{
    private readonly ICurrentUser _currentUser;
    private readonly IUserRepository _userRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDepartmentMemberRepository _departmentMemberRepository;
    private readonly IEmployeeProfileRepository _employeeRepository;

    public SearchEmployeesQueryHandler(
        IChatRepository chats,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IUserRepository userRepository,
        IDepartmentRepository departmentRepository,
        IDepartmentMemberRepository departmentMemberRepository,
        IEmployeeProfileRepository employeeRepository)
        : base(chats, currentUser, unitOfWork)
    {
        _currentUser = currentUser;
        _userRepository = userRepository;
        _departmentRepository = departmentRepository;
        _departmentMemberRepository = departmentMemberRepository;
        _employeeRepository = employeeRepository;
    }

    public async Task<Result<IReadOnlyList<EmployeeSearchItem>>> Handle(
        SearchEmployeesQuery request,
        CancellationToken cancellationToken)
    {
        if (UserId == Guid.Empty)
            return InvalidUser<IReadOnlyList<EmployeeSearchItem>>();

        var scope = await DepartmentManagerSyncHelper.ResolveEmployeeManagementScopeAsync(
            _currentUser,
            _userRepository,
            _departmentRepository,
            _departmentMemberRepository,
            _employeeRepository,
            cancellationToken,
            allowUpdatePermissionAsFullAccess: false);

        IReadOnlyList<EmployeeSearchItem> employees;
        if (scope.HasFullAccess)
        {
            employees = await Chats.SearchEmployeesAsync(
                UserId,
                request.Search,
                request.DepartmentId,
                cancellationToken);
        }
        else
        {
            var allowedDepartmentIds = scope.ManagedDepartmentIds.ToHashSet();
            if (allowedDepartmentIds.Count == 0 &&
                _currentUser.UserId is Guid callerId &&
                callerId != Guid.Empty)
            {
                var callerProfile = await _employeeRepository.GetByUserIdAsync(
                    callerId,
                    cancellationToken);
                if (callerProfile is { IsActive: true })
                    allowedDepartmentIds.Add(callerProfile.DepartmentId);
            }

            if (request.DepartmentId.HasValue)
            {
                if (!allowedDepartmentIds.Contains(request.DepartmentId.Value))
                {
                    employees = Array.Empty<EmployeeSearchItem>();
                }
                else
                {
                    employees = await Chats.SearchEmployeesAsync(
                        UserId,
                        request.Search,
                        request.DepartmentId,
                        cancellationToken);
                }
            }
            else
            {
                var departmentResults = await Task.WhenAll(
                    allowedDepartmentIds.Select(departmentId =>
                        Chats.SearchEmployeesAsync(
                            UserId,
                            request.Search,
                            departmentId,
                            cancellationToken)));

                employees = departmentResults
                    .SelectMany(result => result)
                    .DistinctBy(employee => employee.UserId)
                    .ToArray();
            }
        }

        return Result.Success<IReadOnlyList<EmployeeSearchItem>>(employees);
    }
}
