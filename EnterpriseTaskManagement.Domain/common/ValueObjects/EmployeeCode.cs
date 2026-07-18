using EnterpriseTaskManagement.Domain.Common.Results;

namespace EnterpriseTaskManagement.Domain.Common.ValueObjects;

/// <summary>
/// Represents an employee code.
/// Example: EMP000001
/// </summary>
public sealed class EmployeeCode : ValueObject
{
    private EmployeeCode()
    {
    }

    private EmployeeCode(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<EmployeeCode> Create(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return Result.Failure<EmployeeCode>(
                new Error(
                    "EmployeeCode.Required",
                    "Employee code is required."));

        code = code.Trim().ToUpperInvariant();

        if (!code.StartsWith("EMP"))
            return Result.Failure<EmployeeCode>(
                new Error(
                    "EmployeeCode.Invalid",
                    "Employee code must start with EMP."));

        return Result.Success(new EmployeeCode(code));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString()
        => Value;
}