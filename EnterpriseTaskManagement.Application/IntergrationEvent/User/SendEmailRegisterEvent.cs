
using EnterpriseTaskManagement.Domain.Common.Interfaces;
using MediatR;

namespace EnterpriseTaskManagement.Application.IntergrationEvent.User;
public sealed record UserRegisteredIntegrationEvent(
    Guid UserId,
    string Email,
    string Username) : IIntegrationEvent;