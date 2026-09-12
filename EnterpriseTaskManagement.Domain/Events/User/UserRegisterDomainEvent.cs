using EnterpriseTaskManagement.Domain.Common.Events;

namespace EnterpriseTaskManagement.Domain.Events.User;

public sealed class UserRegisterDomainEvent : DomainEvent
{
    public UserRegisterDomainEvent(Guid userId, string email, string username)
    {
        UserId = userId;
        Email = email;
        Username = username;
        
    }

    public Guid UserId { get; }
    public string Email { get; }
    public string Username { get; }
}