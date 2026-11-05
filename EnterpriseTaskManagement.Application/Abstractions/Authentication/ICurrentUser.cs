namespace EnterpriseTaskManagement.Application.Abstractions.Authentication;

public interface ICurrentUser
{
    Guid? UserId { get; }
    Guid? EmployeeId { get; }
    Guid? DepartmentId { get; }
    IReadOnlyCollection<string> Roles { get; }
    bool IsAdmin { get; }
    Guid? SessionId { get; }

    Guid? SessionToken { get; }
}