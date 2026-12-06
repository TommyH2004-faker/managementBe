using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.AddProjectMember;

public sealed record RemoveProjectMemberResultDto(
    Guid ProjectId,
    Guid RemovedUserId,
    int ReassignedTaskCount,
    int UnassignedTaskCount,
    int PreservedCompletedTaskCount);

[AuthorizePermission(PermissionConstants.ProjectMember.Remove)]
public sealed class RemoveProjectMemberCommand
    : IRequest<Result<RemoveProjectMemberResultDto>>
{
    public Guid ProjectId { get; init; }

    public Guid UserId { get; init; }

    /// <summary>
    /// Phương án xử lý các công việc CHƯA hoàn thành: "Reassign" (chuyển giao) hoặc "Unassign" (bỏ gán).
    /// Bắt buộc phải truyền khi thành viên còn ít nhất 1 công việc chưa hoàn thành.
    /// </summary>
    public string? TaskAction { get; init; }

    /// <summary>
    /// ID thành viên nhận bàn giao (bắt buộc khi TaskAction = "Reassign").
    /// </summary>
    public Guid? ReassignToUserId { get; init; }

    public RemoveProjectMemberCommand(
        Guid projectId,
        Guid userId,
        string? taskAction = null,
        Guid? reassignToUserId = null)
    {
        ProjectId = projectId;
        UserId = userId;
        TaskAction = taskAction;
        ReassignToUserId = reassignToUserId;
    }
}