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

        // Tìm người để chat: cho phép tìm trong toàn công ty, nhưng chỉ trả về thông tin tối thiểu (UserId, FullName, AvatarUrl).
        var employees = await Chats.SearchEmployeesAsync(
            UserId,
            request.Search,
            request.DepartmentId,
            cancellationToken);

        return Result.Success<IReadOnlyList<EmployeeSearchItem>>(employees);
    }
}
