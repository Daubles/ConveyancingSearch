namespace ConveyancingSearch.Domain.Abstractions;

public class Result
{
    protected Result(bool ok, Error error)
    {
        if (ok && error != Error.None)
            throw new InvalidOperationException("A successful result can't have an error.");
        if (!ok && error == Error.None)
            throw new InvalidOperationException("A failed result must have an error.");

        IsSuccess = ok;
        Error = error;

    }
    
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error Error { get; }
    public static Result Success() => new(true, Error.None);
    public static Result Failure(Error error) => new(false, error);
    public static Result<T> Success<T>(T value) => new(value, true, Error.None);
    public static Result<T> Failure<T>(Error err) => new(default, false, err);
    public static implicit operator Result(Error error) => Failure(error);
}

public class Result<T> : Result
{
    protected internal Result(T? value, bool ok, Error err) : base(ok, err) => Value = value;
    public T Value => IsSuccess
        ? field!
        : throw new InvalidOperationException($"Can't read the value of a failed result ({Error.Code}).");

    // A null value is a bug rather than an expected failure, so it throws instead of becoming an error result.
    public static implicit operator Result<T>(T? val) =>
        val is not null ? Success(val) : throw new ArgumentNullException(nameof(val), "A result value can't be null.");
    public static implicit operator Result<T>(Error error) => Failure<T>(error);
}
