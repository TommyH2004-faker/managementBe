using System.Reflection;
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
    private readonly IAuditTrail _audit;

    public ProjectAccessBehavior(
        IProjectAccessService projectAccessService,
        IAuditTrail audit)
    {
        _projectAccessService = projectAccessService;
        _audit = audit;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var property = request.GetType().GetProperty(
            "ProjectId",
            BindingFlags.Public | BindingFlags.Instance);

        Guid? projectId = null;
        var hasProjectResource = false;
        if (property?.PropertyType == typeof(Guid))
        {
            hasProjectResource = true;
            projectId = (Guid)property.GetValue(request)!;
        }
        else
        {
            var taskProperty = request.GetType().GetProperty(
                "TaskId",
                BindingFlags.Public | BindingFlags.Instance);

            if (taskProperty?.PropertyType == typeof(Guid))
            {
                hasProjectResource = true;
                projectId = await _projectAccessService.GetTaskProjectIdAsync(
                    (Guid)taskProperty.GetValue(request)!,
                    cancellationToken);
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

        if (request.GetType().Name != "ChangeProjectStatusCommand" &&
            request.GetType().Name != "DeleteProjectCommand" &&
            request.GetType().Name.EndsWith("Command", StringComparison.Ordinal) &&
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
