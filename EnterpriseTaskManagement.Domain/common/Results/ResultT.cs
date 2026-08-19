// namespace EnterpriseTaskManagement.Domain.Common.Results;

// /// <summary>
// /// Represents operation result with value.
// /// </summary>
// public sealed class Result<T> : Result
// {
//     internal Result(
//         T? value,
//         bool isSuccess,
//         Error error)
//         : base(isSuccess, error)
//     {
//         Value = value;
//     }

//     public T? Value { get; }
// }

namespace EnterpriseTaskManagement.Domain.Common.Results;

/// <summary>
/// Represents operation result with value.
/// </summary>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    internal Result(
        T? value,
        bool isSuccess,
        Error error)
        : base(isSuccess, error)
    {
        _value = value;
    }

    public T Value =>
        IsSuccess
            ? _value!
            : throw new InvalidOperationException(
                "Cannot access Value of a failed result.");
}