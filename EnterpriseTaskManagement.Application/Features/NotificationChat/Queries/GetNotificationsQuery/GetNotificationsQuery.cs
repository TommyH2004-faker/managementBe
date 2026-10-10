using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.NotificationChat.Queries.GetNotificationsQuery;
public sealed record GetNotificationsQuery(string Kind, int Page, int PageSize)
    : IRequest<Result<NotificationPage>>;