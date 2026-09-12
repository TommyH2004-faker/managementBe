using EnterpriseTaskManagement.Domain.Common.Interfaces;

namespace EnterpriseTaskManagement.Domain.Events.User; 
public record EmailRegistedIntergrationEvent(
    Guid UserId,
    string Email,
    string Username,
    string VerificationCode) : IIntegrationEvent
{
}