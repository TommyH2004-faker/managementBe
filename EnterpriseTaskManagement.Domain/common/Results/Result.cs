namespace EnterpriseTaskManagement.Domain.Common.Results;

/// <summary>
/// Represents operation result.
/// </summary>
public class Result
{
    protected Result(bool isSuccess, Error error)
    {
        if (isSuccess && error != Error.None)
            throw new ArgumentException();

        if (!isSuccess && error == Error.None)
            throw new ArgumentException();

        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public Error Error { get; }

    public static Result Success()
        => new(true, Error.None);

    public static Result Failure(Error error )
        => new(false, error);

    public static Result<T> Success<T>(T value)
        => new(value, true, Error.None);

    public static Result<T> Failure<T>(Error error)
        => new(default, false, error);


}