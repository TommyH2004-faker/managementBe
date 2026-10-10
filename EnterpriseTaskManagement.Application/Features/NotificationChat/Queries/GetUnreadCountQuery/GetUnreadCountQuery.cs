using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Features.NotificationChat.Queries.GetUnreadCountQuery;
public sealed record GetUnreadCountQuery : IRequest<Result<UnreadCountDto>>;
