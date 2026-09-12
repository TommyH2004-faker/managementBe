using EnterpriseTaskManagement.Domain.Common.Events;

namespace EnterpriseTaskManagement.Domain.Events.User;

public sealed class ForgotPasswordUserDomainEvent : DomainEvent
{
    public ForgotPasswordUserDomainEvent(
        Guid userId,
        string email,
        string temporaryPassword)
    {
        UserId = userId;
        Email = email;
        TemporaryPassword = temporaryPassword;
    }

    public Guid UserId { get; }

    public string Email { get; }

    public string TemporaryPassword { get; }
}