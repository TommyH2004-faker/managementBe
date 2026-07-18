using System.Text.RegularExpressions;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Identity.Enums;

namespace EnterpriseTaskManagement.Domain.Common.ValueObjects;

public sealed class PermissionCode : ValueObject
{
    private static readonly Regex CodeRegex =
        new(@"^[A-Z]+\.[A-Z]+$", RegexOptions.Compiled);

    private PermissionCode()
    {
    }

    private PermissionCode(string value)
    {
        Value = value;
    }

    public string Value { get; } = default!;

    /// <summary>
    /// Create from raw string.
    /// Example:
    /// USER.CREATE
    /// PROJECT.DELETE
    /// </summary>
        public static Result<PermissionCode> Create(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Result.Failure<PermissionCode>(
                PermissionErrors.CodeRequired);
        }

        code = code.Trim().ToUpperInvariant();

        if (!CodeRegex.IsMatch(code))
        {
            return Result.Failure<PermissionCode>(
                PermissionErrors.CodeInvalid);
        }

        return Result.Success(new PermissionCode(code));
    }

    /// <summary>
    /// Create from module + action.
    /// </summary>
    public static PermissionCode From(
        PermissionModule module,
        PermissionAction action)
    {
        var result = Create(
            $"{module.ToString().ToUpperInvariant()}." +
            $"{action.ToString().ToUpperInvariant()}");

        if (result.IsFailure)
            throw new InvalidOperationException(result.Error.Description);

        return result.Value!;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString()
        => Value;

    public static implicit operator string(PermissionCode code)
        => code.Value;
}