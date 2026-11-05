using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.command.Delete ; 
public class DeleteDepartmentByIdCommandHandler : IRequestHandler<DeleteDepartmentByIdCommand, Result<bool>>
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    public DeleteDepartmentByIdCommandHandler(IDepartmentRepository departmentRepository, IUnitOfWork unitOfWork , IAuditTrail audit)
    {
        _departmentRepository = departmentRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
    }
    public async Task<Result<bool>> Handle(DeleteDepartmentByIdCommand request, CancellationToken cancellationToken)
    {
        var department = await _departmentRepository.GetByIdAsync(request.Id, cancellationToken);
    if (department is null)
        return Result.Failure<bool>(CommonErrors.NotFound);

    await _audit.RecordAsync(
        AuditModule.HRM, AuditEntityType.Department, department.Id, AuditAction.Delete,
        $"Xoá phòng ban '{department.Name}' (mã: {department.Code}).",
        oldValues: new { department.Id, department.Code, department.Name, department.Description, department.IsActive },
        cancellationToken: cancellationToken);

    await _departmentRepository.DeleteByIdAsync(request.Id, cancellationToken);
    await _unitOfWork.SaveChangesAsync(cancellationToken);
    return Result<bool>.Success(true);
    }

}