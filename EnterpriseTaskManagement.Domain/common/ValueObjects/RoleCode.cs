using EnterpriseTaskManagement.Domain.Common.Results;

namespace EnterpriseTaskManagement.Domain.Common.ValueObjects;

public sealed class RoleCode : ValueObject
{
    private RoleCode()
    {
    }

    private RoleCode(string value)
    {
        Value = value;
    }

    public string Value { get; } = default!;

    public static Result<RoleCode> Create(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return Result.Failure<RoleCode>(
                new Error(
                    "RoleCode.Required",
                    "Role code is required."));

        code = code.Trim().ToUpperInvariant();

        return Result.Success(new RoleCode(code));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString()
        => Value;
}