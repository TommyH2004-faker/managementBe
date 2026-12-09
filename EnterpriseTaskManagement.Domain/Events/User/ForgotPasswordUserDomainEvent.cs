using EnterpriseTaskManagement.Domain.Common.Events;

namespace EnterpriseTaskManagement.Domain.Events.User;

public sealed class ForgotPasswordUserDomainEvent : DomainEvent
{
    public ForgotPasswordUserDomainEvent(
        Guid userId,
        string email,
        string resetToken)
    {
        UserId = userId;
        Email = email;
        ResetToken = resetToken;
    }

    public Guid UserId { get; }

    public string Email { get; }

    public string ResetToken { get; }
}
