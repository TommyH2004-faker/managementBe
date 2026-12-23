using System;
using System.Linq;
using EnterpriseTaskManagement.Application.Handle.Employee.Command.CreateEmployee;
using Xunit;

namespace EnterpriseTaskManagement.Tests;

public sealed class CreateEmployeeCommandValidatorTests
{
    private static CreateEmployeeCommand NewCommand(string email = "nguyenvan@gmail.com") =>
        new(
            EmployeeCode: "NV001",
            FullName: "Nguyen Van A",
            Email: email,
            DepartmentId: Guid.NewGuid(),
            PositionId: Guid.NewGuid());

    private static string? GetErrorMessageFor(CreateEmployeeCommand command, string propertyName)
    {
        var validator = new CreateEmployeeCommandValidator();
        var result = validator.Validate(command);
        return result.Errors
            .FirstOrDefault(e => e.PropertyName == propertyName)
            ?.ErrorMessage;
    }

    [Fact]
    public void Validator_HappyPath_NoEmailErrors()
    {
        var result = new CreateEmployeeCommandValidator().Validate(NewCommand("nguyenvan@gmail.com"));
        Assert.DoesNotContain(result.Errors, e => e.PropertyName == "Email");
    }

    [Fact]
    public void Validator_EmailWrongFormat_BugInEmailFieldWithSpecificMessage()
    {
        var message = GetErrorMessageFor(NewCommand("nguyenvan"), "Email");
        Assert.Equal("Địa chỉ Email không đúng định dạng (ví dụ: ten@gmail.com).", message);
    }

    [Fact]
    public void Validator_EmailGmailTypo_BugInEmailFieldWithSpecificMessage()
    {
        var message = GetErrorMessageFor(NewCommand("nguyenvan@gmail.con"), "Email");
        Assert.Equal("Tên miền Gmail chưa chính xác (vui lòng dùng @gmail.com).", message);
    }

    [Fact]
    public void Validator_EmailMissing_BugInEmailFieldWithSpecificMessage()
    {
        var message = GetErrorMessageFor(NewCommand(email: string.Empty), "Email");
        Assert.Equal("Vui lòng nhập email.", message);
    }

    [Fact]
    public void Validator_MissingEmployeeCode_BugInEmployeeCodeField()
    {
        var command = new CreateEmployeeCommand(
            EmployeeCode: string.Empty,
            FullName: "Nguyen Van A",
            Email: "nguyenvan@gmail.com",
            DepartmentId: Guid.NewGuid(),
            PositionId: Guid.NewGuid());
        var message = GetErrorMessageFor(command, "EmployeeCode");
        Assert.Equal("Vui lòng nhập mã nhân viên.", message);
    }

    [Fact]
    public void Validator_MissingDepartment_BugInDepartmentIdField()
    {
        var command = new CreateEmployeeCommand(
            EmployeeCode: "NV001",
            FullName: "Nguyen Van A",
            Email: "nguyenvan@gmail.com",
            DepartmentId: Guid.Empty,
            PositionId: Guid.NewGuid());
        var message = GetErrorMessageFor(command, "DepartmentId");
        Assert.Equal("Vui lòng chọn phòng ban.", message);
    }
}
