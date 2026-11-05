namespace EnterpriseTaskManagement.Application.Abstractions.Notifications;

public interface ITaskNotificationRecipientResolver
{
    Task<IReadOnlyCollection<Guid>> ResolveAsync(
        Guid taskId,
        Guid actorUserId,
        CancellationToken cancellationToken = default);
}
