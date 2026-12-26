using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.ChangeProjectStatus;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.CreateProject;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.DeleteProject;

using EnterpriseTaskManagement.Application.Features.Projects.Commands.UpdateProject;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.BoardDetail;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.BoardTasks;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectBoards;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectDetail;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectList;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectProgress;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectStatistics;
using EnterpriseTaskManagement.Application.Handle.Project.Command.AddProjectMember;
using EnterpriseTaskManagement.Application.Handle.Project.Command.RequestProjectActivation;
using EnterpriseTaskManagement.Application.Handle.Project.Queries.GetCountProject;
using EnterpriseTaskManagement.Application.Handle.Project.Queries.GetMemberByProjectId;
using EnterpriseTaskManagement.Application.Handle.Project.Queries.GetMemberRemovalCheck;

using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace EnterpriseTaskManagement.API.Controllers;

/// <summary>
/// Project management endpoints.
/// </summary>
[Route("api/v1/projects")]
[Authorize]
public sealed class ProjectController(IMediator mediator) : ApiController
{
    /// <summary>GET /api/v1/projects — Danh sách project có phân trang + filter.</summary>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Project.View)]
    public async Task<IActionResult> GetProjects(
        [FromQuery] ProjectListQuery query,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>POST /api/v1/projects — Tạo project mới.</summary>
    [HttpPost]
    [Authorize(Policy = PermissionConstants.Project.Create)]
    public async Task<IActionResult> Create(
        [FromBody] CreateProjectCommand command,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>GET /api/v1/projects/{projectId} — Chi tiết project.</summary>
    [HttpGet("{projectId:guid}")]
    [Authorize(Policy = PermissionConstants.Project.ViewDetail)]
    public async Task<IActionResult> GetDetail(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ProjectDetailQuery(projectId),
            cancellationToken);
        return HandleResult(result);
    }

    /// <summary>PUT /api/v1/projects/{projectId} — Cập nhật thông tin project.</summary>
    [HttpPut("{projectId:guid}")]
    [Authorize(Policy = PermissionConstants.Project.Update)]
    public async Task<IActionResult> Update(
        Guid projectId,
        [FromBody] UpdateProjectRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateProjectCommand(
            projectId,
            request.Name,
            request.Description,
            request.StartDate,
            request.EndDate,
            request.Priority);

        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>PUT /api/v1/projects/{projectId}/status — Thay đổi trạng thái project.</summary>
    [HttpPut("{projectId:guid}/status")]
    [Authorize(Policy = PermissionConstants.Project.Close)]
    public async Task<IActionResult> ChangeStatus(
        Guid projectId,
        [FromBody] ChangeStatusRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ChangeProjectStatusCommand(projectId, request.Action, request.Reason, request.Force),
            cancellationToken);
        return HandleResult(result);
    }

    /// <summary>PUT/PATCH /api/v1/projects/{projectId}/activate — Mở lại project đã hoàn tất hoặc đã hủy.</summary>
    [HttpPut("{projectId:guid}/activate")]
    [HttpPatch("{projectId:guid}/activate")]
    [Authorize(Policy = PermissionConstants.Project.Close)]
    public async Task<IActionResult> Reopen(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ChangeProjectStatusCommand(projectId, "reopen"),
            cancellationToken);
        return HandleResult(result);
    }

    /// <summary>PUT/PATCH/POST /api/v1/projects/{projectId}/start — Bắt đầu project.</summary>
    [HttpPut("{projectId:guid}/start")]
    [HttpPatch("{projectId:guid}/start")]
    [HttpPost("{projectId:guid}/start")]
    [Authorize(Policy = PermissionConstants.Project.Close)]
    public async Task<IActionResult> Start(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ChangeProjectStatusCommand(projectId, "start"),
            cancellationToken);
        return HandleResult(result);
    }

    /// <summary>POST /api/v1/projects/{projectId}/request-activation — Thành viên gửi thông báo (1 lần duy nhất) đề xuất PM kích hoạt dự án.</summary>
    [HttpPost("{projectId:guid}/request-activation")]
    [Authorize(Policy = PermissionConstants.Project.ViewDetail)]
    public async Task<IActionResult> RequestActivation(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new RequestProjectActivationCommand(projectId),
            cancellationToken);
        return HandleResult(result);
    }

    /// <summary>POST /api/v1/projects/{projectId}/hold — Tạm dừng project.</summary>
    [HttpPost("{projectId:guid}/hold")]
    [Authorize(Policy = PermissionConstants.Project.Close)]
    public async Task<IActionResult> Hold(
        Guid projectId,
        [FromBody] StatusReasonRequest? request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ChangeProjectStatusCommand(projectId, "onhold", request?.Reason),
            cancellationToken);
        return HandleResult(result);
    }

    /// <summary>POST /api/v1/projects/{projectId}/resume — Tiếp tục project.</summary>
    [HttpPost("{projectId:guid}/resume")]
    [Authorize(Policy = PermissionConstants.Project.Close)]
    public async Task<IActionResult> Resume(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ChangeProjectStatusCommand(projectId, "resume"),
            cancellationToken);
        return HandleResult(result);
    }

    /// <summary>POST /api/v1/projects/{projectId}/planning — Đưa dự án về trạng thái Đang lên kế hoạch (Planning).</summary>
    [HttpPost("{projectId:guid}/planning")]
    [Authorize(Policy = PermissionConstants.Project.Update)]
    public async Task<IActionResult> ReturnToPlanning(
        Guid projectId,
        [FromBody] StatusReasonRequest? request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ChangeProjectStatusCommand(projectId, "planning", request?.Reason),
            cancellationToken);
        return HandleResult(result);
    }

    /// <summary>POST /api/v1/projects/{projectId}/complete — Hoàn thành project.</summary>
    [HttpPost("{projectId:guid}/complete")]
    [Authorize(Policy = PermissionConstants.Project.Close)]
    public async Task<IActionResult> Complete(
        Guid projectId,
        [FromQuery] bool force = false,
        [FromBody] StatusReasonRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(
            new ChangeProjectStatusCommand(projectId, "complete", request?.Reason, Force: force),
            cancellationToken);
        return HandleResult(result);
    }

    /// <summary>POST /api/v1/projects/{projectId}/cancel — Hủy project.</summary>
    [HttpPost("{projectId:guid}/cancel")]
    [Authorize(Policy = PermissionConstants.Project.Close)]
    public async Task<IActionResult> Cancel(
        Guid projectId,
        [FromBody] StatusReasonRequest? request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ChangeProjectStatusCommand(projectId, "cancel", request?.Reason),
            cancellationToken);
        return HandleResult(result);
    }

    /// <summary>PUT/PATCH/POST /api/v1/projects/{projectId}/deactivate — Vô hiệu hóa project.</summary>
    [HttpPut("{projectId:guid}/deactivate")]
    [HttpPatch("{projectId:guid}/deactivate")]
    [HttpPost("{projectId:guid}/deactivate")]
    [Authorize(Policy = PermissionConstants.Project.Close)]
    public async Task<IActionResult> Deactivate(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ChangeProjectStatusCommand(projectId, "deactivate"),
            cancellationToken);
        return HandleResult(result);
    }

    /// <summary>DELETE /api/v1/projects/{projectId} — Xóa (soft-delete) project.</summary>
    [HttpDelete("{projectId:guid}")]
    [Authorize(Policy = PermissionConstants.Project.Delete)]
    public async Task<IActionResult> Delete(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new DeleteProjectCommand(projectId),
            cancellationToken);
        return HandleResult(result);
    }

    /// <summary>GET /api/v1/projects/{projectId}/progress — Tiến độ hoàn thành.</summary>
    [HttpGet("{projectId:guid}/progress")]
    [Authorize(Policy = PermissionConstants.Project.ViewDetail)]
    public async Task<IActionResult> GetProgress(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ProjectProgressQuery(projectId),
            cancellationToken);
        return HandleResult(result);
    }

    /// <summary>GET /api/v1/projects/{projectId}/statistics — Thống kê tổng hợp.</summary>
    [HttpGet("{projectId:guid}/statistics")]
    [Authorize(Policy = PermissionConstants.Project.ViewStatistic)]
    public async Task<IActionResult> GetStatistics(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ProjectStatisticsQuery(projectId),
            cancellationToken);
        return HandleResult(result);
    }

    /// <summary>GET /api/v1/projects/{projectId}/boards — Danh sách Kanban boards.</summary>
    [HttpGet("{projectId:guid}/boards")]
    [Authorize(Policy = PermissionConstants.Project.ViewDetail)]
    public async Task<IActionResult> GetBoards(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ProjectBoardsQuery(projectId),
            cancellationToken);
        return HandleResult(result);
    }

    /// <summary>GET /api/v1/projects/{projectId}/boards/{boardId} — Chi tiết board (columns + tasks).</summary>
    [HttpGet("{projectId:guid}/boards/{boardId:guid}")]
    [Authorize(Policy = PermissionConstants.Project.ViewDetail)]
    public async Task<IActionResult> GetBoardDetail(
        Guid projectId,
        Guid boardId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new BoardDetailQuery(projectId, boardId),
            cancellationToken);
        return HandleResult(result);
    }

    // getmembersbyprojectid
    [HttpGet("{projectId:guid}/members")]
        [Authorize(Policy = PermissionConstants.ProjectMember.View)]
        public async Task<IActionResult> GetMembersByProjectId(
            Guid projectId,
            CancellationToken cancellationToken)
        {
            var result = await mediator.Send(
                new GetMemberByProjectIdQuery(projectId),
                cancellationToken);
            return HandleResult(result);
        }
       [HttpPost("{projectId:guid}/members")]
       [Authorize(Policy = PermissionConstants.ProjectMember.Add)]
        public async Task<IActionResult> AddMember(
            Guid projectId,
            [FromBody] AddProjectMemberRequest request,
            CancellationToken cancellationToken)
        {
            var command = new AddProjectMemberCommand(
                projectId,
                request.UserId);

            var result = await mediator.Send(
                command,
                cancellationToken);

            return HandleResult(result);
        }
        [HttpGet("{projectId:guid}/members/{userId:guid}/removal-check")]
        [Authorize(Policy = PermissionConstants.ProjectMember.Remove)]
        public async Task<IActionResult> GetMemberRemovalCheck(
            Guid projectId,
            Guid userId,
            CancellationToken cancellationToken)
        {
            var result = await mediator.Send(
                new GetProjectMemberRemovalCheckQuery(projectId, userId),
                cancellationToken);
            return HandleResult(result);
        }

        [HttpDelete("{projectId:guid}/members/{userId:guid}")]
        [Authorize(Policy = PermissionConstants.ProjectMember.Remove)]
        public async Task<IActionResult> RemoveMember(
            Guid projectId,
            Guid userId,
            [FromQuery] string? taskAction = null,
            [FromQuery] Guid? reassignToUserId = null,
            [FromBody] RemoveProjectMemberRequest? body = null,
            CancellationToken cancellationToken = default)
        {
            var effectiveAction = !string.IsNullOrWhiteSpace(body?.TaskAction)
                ? body.TaskAction
                : taskAction;
            var effectiveTargetId = body?.ReassignToUserId ?? reassignToUserId;

            var command = new RemoveProjectMemberCommand(
                projectId,
                userId,
                effectiveAction,
                effectiveTargetId);

            var result = await mediator.Send(
                command,
                cancellationToken);

            if (result.IsFailure &&
                result.Error.Code == "ProjectMember.IncompleteTasksResolutionRequired")
            {
                var checkResult = await mediator.Send(
                    new GetProjectMemberRemovalCheckQuery(projectId, userId),
                    cancellationToken);

                return Conflict(new
                {
                    isSuccess = false,
                    statusCode = StatusCodes.Status409Conflict,
                    traceId = HttpContext.TraceIdentifier,
                    code = result.Error.Code,
                    message = result.Error.Description,
                    data = checkResult.IsSuccess ? checkResult.Value : null,
                    errors = new[]
                    {
                        new
                        {
                            result.Error.Code,
                            result.Error.Description
                        }
                    }
                });
            }

            return HandleResult(result);
        }

        /// <summary>GET /api/v1/projects/{projectId}/manager-candidates — Lấy danh sách ứng viên hợp lệ để chuyển giao Quản lý dự án.</summary>
        [HttpGet("{projectId:guid}/manager-candidates")]
        [Authorize(Policy = PermissionConstants.Project.Update)]
        public async Task<IActionResult> GetManagerCandidates(
            Guid projectId,
            CancellationToken cancellationToken)
        {
            var result = await mediator.Send(
                new EnterpriseTaskManagement.Application.Handle.Project.Queries.GetProjectManagerCandidates.GetProjectManagerCandidatesQuery(projectId),
                cancellationToken);

            return HandleResult(result);
        }

        /// <summary>POST /api/v1/projects/{projectId}/change-manager — Chuyển Quản lý dự án (Admin hoặc Trưởng phòng chủ quản).</summary>
        [HttpPost("{projectId:guid}/change-manager")]
        [Authorize(Policy = PermissionConstants.Project.Update)]
        public async Task<IActionResult> ChangeManager(
            Guid projectId,
            [FromBody] ChangeProjectManagerRequest request,
            CancellationToken cancellationToken)
        {
            var result = await mediator.Send(
                new EnterpriseTaskManagement.Application.Handle.Project.Command.ChangeProjectManager.ChangeProjectManagerCommand(
                    projectId,
                    request.NewManagerId),
                cancellationToken);

            return HandleResult(result);
        }
        [HttpGet("count")]
        [Authorize(Policy = PermissionConstants.Project.View)]
        public async Task<IActionResult> GetProjectCount(
            CancellationToken cancellationToken)
        {
            var result = await mediator.Send(
                new GetProjectCountQuery(),
                cancellationToken);
            return HandleResult(result);    
        }


}




/// <summary>Body cho PUT /api/v1/projects/{id}/status</summary>
public sealed record ChangeStatusRequest(string Action, string? Reason = null, bool Force = false);

/// <summary>Body tùy chọn cho các thao tác cần lý do.</summary>
public sealed record StatusReasonRequest(string? Reason = null);

/// <summary>Body cho PUT /api/v1/projects/{id}</summary>
public sealed record UpdateProjectRequest(
    string Name,
    string Description,
    DateTime StartDate,
    DateTime? EndDate,
    Domain.Enums.ProjectManagementEnum.ProjectPriority Priority);

/// <summary>Body cho POST /api/v1/projects/{id}/change-manager</summary>
public sealed record ChangeProjectManagerRequest(Guid NewManagerId);

/// <summary>Body tùy chọn cho DELETE /api/v1/projects/{id}/members/{userId}</summary>
public sealed record RemoveProjectMemberRequest(
    string? TaskAction = null,
    Guid? ReassignToUserId = null);