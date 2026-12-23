using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.command.RemoveMember;

public sealed class RemoveDepartmentMemberCommandHandler
    : IRequestHandler<RemoveDepartmentMemberCommand, Result>
{
    private readonly IDepartmentMemberRepository _departmentMemberRepository;
    private readonly IDepartmentAccessService _departmentAccessService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly IEmployeeProfileRepository? _employeeProfileRepository;
    private readonly IDepartmentRepository? _departmentRepository;

    public RemoveDepartmentMemberCommandHandler(
        IDepartmentMemberRepository departmentMemberRepository,
        IDepartmentAccessService departmentAccessService,
        IUnitOfWork unitOfWork,
        IAuditTrail audit,
        IEmployeeProfileRepository? employeeProfileRepository = null,
        IDepartmentRepository? departmentRepository = null)
    {
        _departmentMemberRepository = departmentMemberRepository;
        _departmentAccessService = departmentAccessService;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _employeeProfileRepository = employeeProfileRepository;
        _departmentRepository = departmentRepository;
    }

    public async Task<Result> Handle(
        RemoveDepartmentMemberCommand request,
        CancellationToken cancellationToken)
    {
        // 0. Kiểm tra quyền quản lý phòng ban cụ thể (Admin hoặc Trưởng/Phó phòng của phòng này)
        var canManage = await _departmentAccessService.CanManageDepartmentAsync(
            request.DepartmentId,
            cancellationToken);

        if (!canManage)
        {
            return Result.Failure(DepartmentMemberErrors.NotAuthorized);
        }

        var member = await _departmentMemberRepository.GetMemberAsync(
            request.DepartmentId,
            request.UserId,
            cancellationToken);

        if (member is null || !member.IsActive)
        {
            return Result.Failure(DepartmentMemberErrors.MemberNotFound);
        }

        if (_employeeProfileRepository is not null)
        {
            var profile = await _employeeProfileRepository.GetByUserIdAsync(request.UserId, cancellationToken);
            if (profile is not null && profile.DepartmentId == request.DepartmentId)
            {
                return Result.Failure(new Error(
                    "DepartmentMember.TransferRequired",
                    "Nhân viên đang thuộc biên chế chính thức của phòng ban này. Vui lòng điều chuyển sang phòng ban khác tại mục Quản lý Nhân viên thay vì gỡ trực tiếp.",
                    ErrorType.Validation));
            }
        }

        // Nếu là Head -> kiểm tra xem có phải là Head duy nhất không
        if (member.Role == DepartmentMemberRole.Head)
        {
            var headCount = await _departmentMemberRepository.CountActiveHeadsAsync(
                request.DepartmentId,
                cancellationToken);

            if (headCount <= 1)
            {
                return Result.Failure(DepartmentMemberErrors.CannotRemoveLastHead);
            }
        }

        var removeResult = member.Remove();
        if (removeResult.IsFailure)
        {
            return Result.Failure(removeResult.Error);
        }

        _departmentMemberRepository.Update(member);

        if (_departmentRepository is not null)
        {
            var dept = await _departmentRepository.GetByIdAsync(request.DepartmentId, cancellationToken);
            if (dept is not null && dept.ManagerUserId == request.UserId)
            {
                dept.SetManager(null);
            }
        }

        await _audit.RecordAsync(
            AuditModule.HRM,
            AuditEntityType.DepartmentMember,
            request.DepartmentId,
            AuditAction.RemoveMember,
            $"Xóa thành viên '{member.UserId}' khỏi phòng ban.",
            oldValues: new
            {
                DepartmentId = request.DepartmentId,
                UserId = request.UserId,
                Role = member.Role.ToString()
            },
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
