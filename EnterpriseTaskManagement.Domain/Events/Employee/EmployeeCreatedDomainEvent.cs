using EnterpriseTaskManagement.Domain.Common.Events;

namespace EnterpriseTaskManagement.Domain.Events.Employee;

public sealed class EmployeeCreatedDomainEvent : DomainEvent
{
    public EmployeeCreatedDomainEvent(
        Guid userId,
        Guid employeeId,
        string employeeCode,
        string fullName,
        string email,
        string username,
        string temporaryPassword,
        string departmentName,
        string positionName)
    {
        UserId = userId;
        EmployeeId = employeeId;
        EmployeeCode = employeeCode;
        FullName = fullName;
        Email = email;
        Username = username;
        TemporaryPassword = temporaryPassword;
        DepartmentName = departmentName;
        PositionName = positionName;
    }

    public Guid UserId { get; }
    public Guid EmployeeId { get; }
    public string EmployeeCode { get; }
    public string FullName { get; }
    public string Email { get; }
    public string Username { get; }
    public string TemporaryPassword { get; }
    public string DepartmentName { get; }
    public string PositionName { get; }
}