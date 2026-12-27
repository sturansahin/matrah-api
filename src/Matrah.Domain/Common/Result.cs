namespace Matrah.Domain.Common;

public class Result
{
    protected Result(bool isSuccess, DomainError? error)
    {
        if (isSuccess && error is not null)
            throw new InvalidOperationException("Başarılı sonuç hata içeremez.");
        if (!isSuccess && error is null)
            throw new InvalidOperationException("Başarısız sonuç bir hata içermelidir.");

        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public DomainError? Error { get; }

    public static Result Success() => new(true, null);
    public static Result Failure(DomainError error) => new(false, error);
}

public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T value) : base(true, null) => _value = value;
    private Result(DomainError error) : base(false, error) => _value = default;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Başarısız sonuçtan değer okunamaz.");

    public static Result<T> Success(T value) => new(value);
    public new static Result<T> Failure(DomainError error) => new(error);
}
