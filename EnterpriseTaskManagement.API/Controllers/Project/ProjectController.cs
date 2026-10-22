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
using EnterpriseTaskManagement.Application.Handle.Project.Queries.GetCountProject;
using EnterpriseTaskManagement.Application.Handle.Project.Queries.GetMemberByProjectId;

using MediatR;
using Microsoft.AspNetCore.Mvc;


namespace EnterpriseTaskManagement.API.Controllers;

/// <summary>
/// Project management endpoints.
/// </summary>
[Route("api/v1/projects")]
public sealed class ProjectController(IMediator mediator) : ApiController
{
    /// <summary>GET /api/v1/projects — Danh sách project có phân trang + filter.</summary>
    [HttpGet]
    public async Task<IActionResult> GetProjects(
        [FromQuery] ProjectListQuery query,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(query, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>POST /api/v1/projects — Tạo project mới.</summary>
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateProjectCommand command,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return HandleResult(result);
    }

    /// <summary>GET /api/v1/projects/{projectId} — Chi tiết project.</summary>
    [HttpGet("{projectId:guid}")]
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
    public async Task<IActionResult> ChangeStatus(
        Guid projectId,
        [FromBody] ChangeStatusRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new ChangeProjectStatusCommand(projectId, request.Action),
            cancellationToken);
        return HandleResult(result);
    }

    /// <summary>DELETE /api/v1/projects/{projectId} — Xóa (soft-delete) project.</summary>
    [HttpDelete("{projectId:guid}")]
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
        [HttpDelete("{projectId:guid}/members/{userId:guid}")]
        public async Task<IActionResult> RemoveMember(
            Guid projectId,
            Guid userId,
            CancellationToken cancellationToken)
        {
            var command = new RemoveProjectMemberCommand(
                projectId,
                userId);

            var result = await mediator.Send(
                command,
                cancellationToken);

            return HandleResult(result);
        }
        [HttpGet("count")]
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
public sealed record ChangeStatusRequest(string Action);

/// <summary>Body cho PUT /api/v1/projects/{id}</summary>
public sealed record UpdateProjectRequest(
    string Name,
    string Description,
    DateTime StartDate,
    DateTime? EndDate,
    Domain.Enums.ProjectManagementEnum.ProjectPriority Priority);