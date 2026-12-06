using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Employee.Command.DeleteEmployee;

public sealed class DeleteEmployeeCommandHandler
    : IRequestHandler<DeleteEmployeeCommand, Result>
{
    private readonly IEmployeeProfileRepository _employeeRepository;
    private readonly IUserRepository _userRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IAuditTrail _audit;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteEmployeeCommandHandler(
        IEmployeeProfileRepository employeeRepository,
        IUserRepository userRepository,
        IProjectRepository projectRepository,
        IDepartmentRepository departmentRepository,
        IAuditTrail audit,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
        _projectRepository = projectRepository;
        _departmentRepository = departmentRepository;
        _audit = audit;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        DeleteEmployeeCommand request,
        CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdForUpdateAsync(
            request.EmployeeId,
            cancellationToken);

        if (employee is null)
            return Result.Failure(EmployeeErrors.NotFound);

        // 1. Kiểm tra xem nhân viên có đang là trưởng phòng không
        var isDepartmentManager = await _departmentRepository.CountAsync(
            d => d.ManagerUserId == employee.UserId,
            cancellationToken) > 0;

        if (isDepartmentManager)
        {
            return Result.Failure(EmployeeErrors.HasManagedDepartments);
        }

        // 2. Kiểm tra xem nhân viên có đang là quản lý dự án không
        var isProjectManager = await _projectRepository.HasProjectsManagedByUserAsync(
            employee.UserId,
            cancellationToken);

        if (isProjectManager)
        {
            return Result.Failure(EmployeeErrors.HasManagedProjects);
        }

        await _audit.RecordAsync(
            AuditModule.HRM, AuditEntityType.Employee, employee.Id, AuditAction.Delete,
            $"Xoá nhân viên '{employee.FullName}' (mã: {employee.EmployeeCode}) và tài khoản liên kết.",
            oldValues: new { employee.Id, employee.UserId, employee.EmployeeCode, employee.FullName, employee.Email, employee.DepartmentId, employee.PositionId },
            cancellationToken: cancellationToken);

        await _employeeRepository.DeleteAsync(employee, cancellationToken);
        await _userRepository.DeleteAsync(employee.UserId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}