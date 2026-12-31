namespace Steward.Application.Common.Results;

public sealed class Result<T>
{
    private readonly T _value = default!;

    public bool IsSuccess => Error is null;

    public bool IsFailure => !IsSuccess;

    public ApplicationError? Error { get; }

    public T Value => IsSuccess
        ? _value
        : throw new InvalidOperationException(
            "Cannot retrieve the value of a failed result.");

    private Result(T value)
    {
        _value = value;
    }

    private Result(ApplicationError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        Error = error;
    }

    public static Result<T> Success(T value)
    {
        return new Result<T>(value);
    }

    public static Result<T> Failure(ApplicationError error)
    {
        return new Result<T>(error);
    }
}
