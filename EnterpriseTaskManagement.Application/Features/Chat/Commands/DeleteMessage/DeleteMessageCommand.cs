using MediatR;
using EnterpriseTaskManagement.Domain.Common.Results;

namespace EnterpriseTaskManagement.Application.Features.Chat;

public sealed record DeleteMessageCommand(Guid MessageId) : IRequest<Result>;
