using EnterpriseTaskManagement.Domain.Common.Interfaces;

namespace EnterpriseTaskManagement.Application.IntergrationEvent.Employee;

public sealed record EmployeeCreatedIntegrationEvent(
    Guid UserId,
    Guid EmployeeId,
    string EmployeeCode,
    string FullName,
    string Email,
    string Username,
    string TemporaryPassword,
    string DepartmentName,
    string PositionName) : IIntegrationEvent;