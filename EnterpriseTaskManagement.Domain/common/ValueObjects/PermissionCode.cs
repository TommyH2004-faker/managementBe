using System.Text.RegularExpressions;

using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;

namespace EnterpriseTaskManagement.Domain.Common.ValueObjects;

/// <summary>
/// Represents a permission code.
/// Examples:
/// AUTH.LOGIN
/// AUTH.CHANGE_PASSWORD
/// USER.CREATE
/// USER.VIEW_DETAIL
/// PROJECT.DELETE
/// </summary>
public sealed class PermissionCode : ValueObject
{
    private static readonly Regex CodeRegex =
        new(
            @"^[A-Z][A-Z0-9_]*\.[A-Z][A-Z0-9_]*$",
            RegexOptions.Compiled);

    private PermissionCode()
    {
    }

    private PermissionCode(string value)
    {
        Value = value;
    }

    /// <summary>
    /// Permission code.
    /// Example:
    /// USER.CREATE
    /// </summary>
    public string Value { get; } = default!;

    /// <summary>
    /// Creates a PermissionCode from a raw string.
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

        return Result.Success(
            new PermissionCode(code));
    }

    /// <summary>
    /// Creates a PermissionCode from module and action.
    /// </summary>
    public static PermissionCode From(
        string module,
        string action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(module);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);

        var result = Create(
            $"{module.Trim().ToUpperInvariant()}." +
            $"{action.Trim().ToUpperInvariant()}");

        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                result.Error.Description);
        }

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