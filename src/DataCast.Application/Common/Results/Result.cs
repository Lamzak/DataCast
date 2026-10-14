namespace DataCast.Application.Common.Results;

// Lets pipeline behaviors build a failed response without knowing the concrete result type.
public interface IFailureFactory<TSelf>
{
    static abstract TSelf CreateFailure(IReadOnlyList<Error> errors);
}

public class Result : IFailureFactory<Result>
{
    protected Result(bool isSuccess, IReadOnlyList<Error> errors)
    {
        if (isSuccess && errors.Count > 0)
            throw new ArgumentException("A successful result cannot contain errors.", nameof(errors));
        if (!isSuccess && errors.Count == 0)
            throw new ArgumentException("A failed result must contain at least one error.", nameof(errors));

        IsSuccess = isSuccess;
        Errors = errors;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public IReadOnlyList<Error> Errors { get; }
    public Error? FirstError => Errors.Count > 0 ? Errors[0] : null;

    public static Result Success() => new(true, []);
    public static Result Failure(Error error) => new(false, [error]);
    public static Result Failure(IReadOnlyList<Error> errors) => new(false, errors);

    public static Result<T> Success<T>(T value) => Result<T>.Success(value);
    public static Result<T> Failure<T>(Error error) => Result<T>.Failure(error);

    static Result IFailureFactory<Result>.CreateFailure(IReadOnlyList<Error> errors) => Failure(errors);

    public static implicit operator Result(Error error) => Failure(error);
}

public sealed class Result<T> : Result, IFailureFactory<Result<T>>
{
    private readonly T? _value;

    private Result(T? value, bool isSuccess, IReadOnlyList<Error> errors) : base(isSuccess, errors)
    {
        _value = value;
    }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot access the value of a failed result.");

    public static Result<T> Success(T value) => new(value, true, []);
    public new static Result<T> Failure(Error error) => new(default, false, [error]);
    public new static Result<T> Failure(IReadOnlyList<Error> errors) => new(default, false, errors);

    static Result<T> IFailureFactory<Result<T>>.CreateFailure(IReadOnlyList<Error> errors) => Failure(errors);

    public static implicit operator Result<T>(T value) => Success(value);
    public static implicit operator Result<T>(Error error) => Failure(error);
}
