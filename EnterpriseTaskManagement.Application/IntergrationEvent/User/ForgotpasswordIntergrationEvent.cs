using EnterpriseTaskManagement.Domain.Common.Interfaces;
using MediatR;

namespace EnterpriseTaskManagement.Application.IntegrationEvents.User;

public sealed record ForgotPasswordIntegrationEvent(
    Guid UserId,
    string Email,
    string TemporaryPassword)
    : IIntegrationEvent;