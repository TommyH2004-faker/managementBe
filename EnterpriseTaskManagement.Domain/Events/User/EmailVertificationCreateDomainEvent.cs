using EnterpriseTaskManagement.Domain.Common.Events;

namespace EnterpriseTaskManagement.Domain.Events.User;
public sealed class EmailVertificationCreateDomainEvent : DomainEvent
{
    public EmailVertificationCreateDomainEvent(
        Guid userId,
        string email,
        string username,
        string verificationCode)
    {
        UserId = userId;
        Email = email;
        Username = username;
        VerificationCode = verificationCode;
    }

    public Guid UserId { get; }
    public string Email { get; }
    public string Username { get; }
    public string VerificationCode { get; }
}