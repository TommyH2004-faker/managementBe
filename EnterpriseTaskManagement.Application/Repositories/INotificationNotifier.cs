using EnterpriseTaskManagement.Application.DTOs;
namespace EnterpriseTaskManagement.Application.Repositories;
public interface INotificationNotifier
{
    /// <param name="userId">Identity UserId (không phải EmployeeProfile.Id).</param>
    Task NotificationReceivedAsync(
        Guid userId,
        NotificationItem item,
        CancellationToken cancellationToken);
}