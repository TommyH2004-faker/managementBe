
using EnterpriseTaskManagement.Domain.Common.Interfaces;
using MediatR;

namespace EnterpriseTaskManagement.Application.IntergrationEvent.User;
public sealed record c(
    Guid UserId,
    string Email,
    string Username
) : IIntegrationEvent;