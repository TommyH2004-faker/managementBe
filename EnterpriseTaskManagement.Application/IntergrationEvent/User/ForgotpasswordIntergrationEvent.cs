using EnterpriseTaskManagement.Domain.Common.Interfaces;

namespace EnterpriseTaskManagement.Application.IntegrationEvents.User;

public sealed record ForgotPasswordIntegrationEvent(
    Guid UserId,
    string Email,
    string ResetToken)
    : IIntegrationEvent;
