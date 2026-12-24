namespace Nova.Platform.Contracts;

/// <summary>
/// Represents the outcome of an operation that may succeed or fail.
/// Success carries a value; failure carries an error code and optional message/details.
/// </summary>
/// <typeparam name="T">The type of the success value.</typeparam>
public readonly record struct Result<T>
{
    private readonly T? _value;
    private readonly string? _errorCode;
    private readonly string? _message;
    private readonly IDictionary<string, string>? _details;

    private Result(T? value, bool isSuccess, string? errorCode, string? message, IDictionary<string, string>? details)
    {
        _value = value;
        IsSuccess = isSuccess;
        _errorCode = errorCode;
        _message = message;
        _details = details;
    }

    /// <summary>True if the operation succeeded.</summary>
    public bool IsSuccess { get; }

    /// <summary>True if the operation failed.</summary>
    public bool IsFailure => !IsSuccess;

    /// <summary>The success value. Throws <see cref="InvalidOperationException"/> when <see cref="IsFailure"/> is true.</summary>
    public T Value
    {
        get
        {
            if (IsFailure)
                throw new InvalidOperationException("Cannot access Value on a failed result.");
            return _value!;
        }
    }

    /// <summary>The error code. Empty when <see cref="IsSuccess"/> is true.</summary>
    public string ErrorCode => _errorCode ?? string.Empty;

    /// <summary>The human-readable error message. Empty when <see cref="IsSuccess"/> is true.</summary>
    public string Message => _message ?? string.Empty;

    /// <summary>Additional structured error details.</summary>
    public IReadOnlyDictionary<string, string> Details => _details as IReadOnlyDictionary<string, string> ?? new Dictionary<string, string>();

    /// <summary>Creates a successful result carrying the given value.</summary>
    public static Result<T> Success(T value) => new(value, true, null, null, null);

    /// <summary>Creates a failed result with the given error code and message.</summary>
    public static Result<T> Failure(string errorCode, string message, IDictionary<string, string>? details = null)
        => new(default, false, errorCode, message, details);

    /// <summary>Creates a failed result from an exception.</summary>
    public static Result<T> FromException(Exception exception, string? errorCode = null)
        => new(default, false, errorCode ?? "Exception", exception.Message, null);
}

/// <summary>
/// Represents the outcome of an operation that may succeed or fail without carrying a value.
/// </summary>
public readonly record struct Result
{
    private readonly string? _errorCode;
    private readonly string? _message;
    private readonly IDictionary<string, string>? _details;

    private Result(bool isSuccess, string? errorCode, string? message, IDictionary<string, string>? details)
    {
        IsSuccess = isSuccess;
        _errorCode = errorCode;
        _message = message;
        _details = details;
    }

    /// <summary>True if the operation succeeded.</summary>
    public bool IsSuccess { get; }

    /// <summary>True if the operation failed.</summary>
    public bool IsFailure => !IsSuccess;

    /// <summary>The error code. Empty when <see cref="IsSuccess"/> is true.</summary>
    public string ErrorCode => _errorCode ?? string.Empty;

    /// <summary>The human-readable error message. Empty when <see cref="IsSuccess"/> is true.</summary>
    public string Message => _message ?? string.Empty;

    /// <summary>Additional structured error details.</summary>
    public IReadOnlyDictionary<string, string> Details => _details as IReadOnlyDictionary<string, string> ?? new Dictionary<string, string>();

    /// <summary>Creates a successful result.</summary>
    public static Result Success() => new(true, null, null, null);

    /// <summary>Creates a failed result with the given error code and message.</summary>
    public static Result Failure(string errorCode, string message, IDictionary<string, string>? details = null)
        => new(false, errorCode, message, details);

    /// <summary>Creates a failed result from an exception.</summary>
    public static Result FromException(Exception exception, string? errorCode = null)
        => new(false, errorCode ?? "Exception", exception.Message, null);
}
