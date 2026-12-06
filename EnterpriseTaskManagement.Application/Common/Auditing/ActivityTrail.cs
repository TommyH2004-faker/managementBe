
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Audit;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;

namespace EnterpriseTaskManagement.Application.Common.Auditing;

public sealed class ActivityTrail : IActivityTrail
{
    private readonly IActivityLogRepository _activityLogRepository;
    private readonly IEmployeeProfileRepository _employeeRepository;
    private readonly ICurrentUser _currentUser;

    public Guid? LastRecordedActivityId { get; private set; }

    public ActivityTrail(
        IActivityLogRepository activityLogRepository,
        IEmployeeProfileRepository employeeRepository,
        ICurrentUser currentUser)
    {
        _activityLogRepository = activityLogRepository;
        _employeeRepository = employeeRepository;
        _currentUser = currentUser;
    }

    public async Task RecordAsync(
        ActivityType activityType,
        Guid entityId,
        string title,
        string? description = null,
        CancellationToken cancellationToken = default)
    {
        // ActorUserId là ID tài khoản đăng nhập, không phải EmployeeProfile.Id.
        if (_currentUser.UserId is not Guid userId ||
            userId == Guid.Empty)
        {
            // Không có người dùng hợp lệ thì không thể ghi nhận actor.
            return;
        }

        // EmployeeProfile là tùy chọn vì tài khoản admin gốc có thể
        // chỉ tồn tại trong bảng Users.
        var employee = await _employeeRepository.GetByUserIdAsync(
            userId,
            cancellationToken);

        var employeeId = employee?.Id;

        var activityDescription = string.IsNullOrWhiteSpace(description)
            ? title
            : description;

        var created = ActivityLog.Create(
            actorUserId: userId,
            employeeId: employeeId,
            activityType: activityType,
            entityId: entityId,
            title: title,
            description: activityDescription);

        if (created.IsFailure)
        {
            throw new InvalidOperationException(
                $"Invalid activity entry [{created.Error.Code}]: " +
                created.Error.Description);
        }

        LastRecordedActivityId = created.Value.Id;

        await _activityLogRepository.AddAsync(
            created.Value,
            cancellationToken);
    }
}
