using System.Reflection;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.API.Common.Authorization;

public sealed class ProjectAccessBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IProjectAccessService _projectAccessService;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditTrail _audit;

    public ProjectAccessBehavior(
        IProjectAccessService projectAccessService,
        ICurrentUser currentUser,
        IAuditTrail audit)
    {
        _projectAccessService = projectAccessService;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestType = request.GetType();
        var requestName = requestType.Name;
        var requestNamespace = requestType.Namespace ?? string.Empty;

        // Bỏ qua các module Chat / Auth / AIChat / RecycleBin (RecycleBin thao tác trên bản ghi IsDeleted = true và tự kiểm tra quyền trong Handler)
        if (requestNamespace.Contains(".Chat.", StringComparison.Ordinal) ||
            requestNamespace.Contains(".ConversationChat.", StringComparison.Ordinal) ||
            requestNamespace.Contains(".AIChat.", StringComparison.Ordinal) ||
            requestNamespace.Contains(".RecycleBin.", StringComparison.Ordinal))
        {
            return await next();
        }

        var property = requestType.GetProperty(
            "ProjectId",
            BindingFlags.Public | BindingFlags.Instance);

        Guid? projectId = null;
        var hasProjectResource = false;
        if (property?.PropertyType == typeof(Guid))
        {
            hasProjectResource = true;
            projectId = (Guid)property.GetValue(request)!;
        }
        else if (property?.PropertyType == typeof(Guid?) && property.GetValue(request) is Guid nullableProjId && nullableProjId != Guid.Empty)
        {
            hasProjectResource = true;
            projectId = nullableProjId;
        }
        else
        {
            var taskProperty = requestType.GetProperty(
                "TaskId",
                BindingFlags.Public | BindingFlags.Instance);

            if (taskProperty?.PropertyType == typeof(Guid))
            {
                hasProjectResource = true;
                projectId = await _projectAccessService.GetTaskProjectIdAsync(
                    (Guid)taskProperty.GetValue(request)!,
                    cancellationToken);
            }
            else if (taskProperty?.PropertyType == typeof(Guid?) && taskProperty.GetValue(request) is Guid nullableTaskId && nullableTaskId != Guid.Empty)
            {
                hasProjectResource = true;
                projectId = await _projectAccessService.GetTaskProjectIdAsync(
                    nullableTaskId,
                    cancellationToken);
            }
            else
            {
                var checklistProperty = requestType.GetProperty(
                    "ChecklistId",
                    BindingFlags.Public | BindingFlags.Instance);

                if (checklistProperty?.PropertyType == typeof(Guid))
                {
                    hasProjectResource = true;
                    projectId = await _projectAccessService.GetChecklistProjectIdAsync(
                        (Guid)checklistProperty.GetValue(request)!,
                        cancellationToken);
                }
                else
                {
                    var idProperty = requestType.GetProperty(
                        "Id",
                        BindingFlags.Public | BindingFlags.Instance);

                    if (idProperty?.PropertyType == typeof(Guid))
                    {
                        var entityId = (Guid)idProperty.GetValue(request)!;
                        if (requestName.Contains("Attachment", StringComparison.OrdinalIgnoreCase))
                        {
                            hasProjectResource = true;
                            projectId = await _projectAccessService.GetAttachmentProjectIdAsync(entityId, cancellationToken);
                        }
                        else if (requestName.Contains("ChecklistItem", StringComparison.OrdinalIgnoreCase))
                        {
                            hasProjectResource = true;
                            projectId = await _projectAccessService.GetChecklistItemProjectIdAsync(entityId, cancellationToken);
                        }
                        else if (requestName.Contains("Checklist", StringComparison.OrdinalIgnoreCase))
                        {
                            hasProjectResource = true;
                            projectId = await _projectAccessService.GetChecklistProjectIdAsync(entityId, cancellationToken);
                        }
                        else if (requestName.Contains("Comment", StringComparison.OrdinalIgnoreCase))
                        {
                            hasProjectResource = true;
                            projectId = await _projectAccessService.GetCommentProjectIdAsync(entityId, cancellationToken);
                        }
                        else if (requestName.Contains("Label", StringComparison.OrdinalIgnoreCase))
                        {
                            hasProjectResource = true;
                            projectId = await _projectAccessService.GetLabelProjectIdAsync(entityId, cancellationToken);
                        }
                    }
                    else
                    {
                        var successorTaskProp = requestType.GetProperty("SuccessorTaskId", BindingFlags.Public | BindingFlags.Instance);
                        var dependencyIdProp = requestType.GetProperty("DependencyId", BindingFlags.Public | BindingFlags.Instance);
                        var workLogIdProp = requestType.GetProperty("WorkLogId", BindingFlags.Public | BindingFlags.Instance);

                        if (successorTaskProp?.PropertyType == typeof(Guid))
                        {
                            hasProjectResource = true;
                            projectId = await _projectAccessService.GetTaskProjectIdAsync((Guid)successorTaskProp.GetValue(request)!, cancellationToken);
                        }
                        else if (dependencyIdProp?.PropertyType == typeof(Guid))
                        {
                            hasProjectResource = true;
                            projectId = await _projectAccessService.GetDependencyProjectIdAsync((Guid)dependencyIdProp.GetValue(request)!, cancellationToken);
                        }
                        else if (workLogIdProp?.PropertyType == typeof(Guid))
                        {
                            hasProjectResource = true;
                            projectId = await _projectAccessService.GetWorkLogProjectIdAsync((Guid)workLogIdProp.GetValue(request)!, cancellationToken);
                        }
                    }
                }
            }
        }

        if (!hasProjectResource)
            return await next();

        if (!projectId.HasValue ||
            !await _projectAccessService.CanAccessAsync(
                projectId.Value,
                ProjectAction.View,
                cancellationToken))
        {
            await _audit.RecordAsync(
                AuditModule.ProjectManagement,
                AuditEntityType.Project,
                projectId ?? Guid.Empty,
                AuditAction.Reject,
                "Từ chối truy cập dự án ngoài phạm vi.",
                newValues: new { Request = request.GetType().Name },
                cancellationToken: cancellationToken);
            return CreateFailureResponse<TResponse>(ProjectErrors.ProjectAccessDenied);
        }

        var isWriteCommand = requestName.EndsWith("Command", StringComparison.Ordinal);

        // Kiểm tra người gọi phải là thành viên, PM hoặc Admin đối với mọi lệnh ghi thuộc dự án/task
        if (isWriteCommand &&
            requestName != "ChangeProjectStatusCommand" &&
            requestName != "DeleteProjectCommand" &&
            requestName != "UpdateProjectCommand" &&
            requestName != "AddProjectMemberCommand" &&
            requestName != "RemoveProjectMemberCommand")
        {
            if (_currentUser.UserId is not Guid currentUserId || currentUserId == Guid.Empty)
                return CreateFailureResponse<TResponse>(CommonErrors.Unauthorized);

            var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(
                projectId.Value,
                currentUserId,
                cancellationToken);

            if (memberCheck.IsFailure)
                return CreateFailureResponse<TResponse>(memberCheck.Error);
        }

        // Các lệnh quản trị dự án (Status, Delete, Update, Add/RemoveMember) tự kiểm tra bảng trạng thái dự án chi tiết trong Handler/ProjectGuard (cho phép OnHold đối với Admin/PM)
        if (isWriteCommand &&
            requestName != "ChangeProjectStatusCommand" &&
            requestName != "DeleteProjectCommand" &&
            requestName != "UpdateProjectCommand" &&
            requestName != "AddProjectMemberCommand" &&
            requestName != "RemoveProjectMemberCommand" &&
            !await _projectAccessService.CanWriteAsync(projectId.Value, cancellationToken))
        {
            return CreateFailureResponse<TResponse>(ProjectErrors.ProjectNotWritable);
        }

        return await next();
    }

    private static T CreateFailureResponse<T>(Error error)
    {
        var responseType = typeof(T);

        if (responseType == typeof(Result))
            return (T)(object)Result.Failure(error);

        if (responseType.IsGenericType &&
            responseType.GetGenericTypeDefinition() == typeof(Result<>))
        {
            var method = typeof(Result)
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Single(x =>
                    x.Name == nameof(Result.Failure) &&
                    x.IsGenericMethodDefinition &&
                    x.GetParameters().Length == 1 &&
                    x.GetParameters()[0].ParameterType == typeof(Error));

            var generic = method.MakeGenericMethod(
                responseType.GetGenericArguments()[0]);

            return (T)generic.Invoke(null, new object[] { error })!;
        }

        return default!;
    }
}
