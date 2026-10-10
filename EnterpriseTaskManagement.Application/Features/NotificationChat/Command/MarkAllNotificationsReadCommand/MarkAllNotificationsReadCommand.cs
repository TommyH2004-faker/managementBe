using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Features.NotificationChat.Command.MarkAllNotificationsReadCommand;
public sealed record MarkAllNotificationsReadCommand(string Kind)
    : IRequest<Result>;