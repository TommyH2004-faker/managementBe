namespace EnterpriseTaskManagement.Application.Abstractions.Authentication;

public interface ICurrentUser
{
    Guid? UserId { get; }
    Guid? SessionId { get; }

    Guid? SessionToken { get; }
}