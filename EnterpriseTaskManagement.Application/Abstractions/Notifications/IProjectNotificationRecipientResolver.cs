namespace EnterpriseTaskManagement.Application.Abstractions.Notifications;

public interface IProjectNotificationRecipientResolver
{
    Task<IReadOnlyCollection<Guid>> ResolveActiveMembersAsync(
        Guid projectId,
        Guid actorUserId,
        CancellationToken cancellationToken = default);
}
