using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Features.NotificationChat.Command.MarkNotificationReadCommand;
public sealed record MarkNotificationReadCommand(Guid NotificationId)
    : IRequest<Result>;