namespace EnterpriseTaskManagement.Application.Handle.Employee.Command.CreateEmployee;

public sealed record CreateEmployeeResponse(
    Guid EmployeeId,
    Guid UserId,
    string EmployeeCode,
    string Username,
    bool LinkedExistingAccount = false);