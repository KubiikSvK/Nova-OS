using Nova.Platform.Contracts;

namespace Nova.Autopilot.Host;

/// <summary>
/// Normalizes the storage/engine <see cref="Result"/> into an HTTP response.
/// Maps domain error codes to stable status codes and adds the error code as a
/// <c>problem+json</c> extension so clients can branch on a machine-readable
/// reason without parsing the human-readable detail.
/// </summary>
public static class ResultMapper
{
    /// <summary>
    /// Maps a successful result to <c>200 OK</c> with the supplied body, or a
    /// failure to the status code that corresponds to its error code.
    /// </summary>
    public static IResult ToResult<T>(Result<T> result, Func<T, IResult> onSuccess)
    {
        if (result.IsFailure)
        {
            return ToFailureResult(result.ErrorCode, result.Message, includeCode: true);
        }

        return onSuccess(result.Value);
    }

    /// <summary>
    /// Maps a non-generic successful result to <c>200 OK</c> or a failure.
    /// </summary>
    public static IResult ToResult(Result result, Func<IResult> onSuccess)
    {
        if (result.IsFailure)
        {
            return ToFailureResult(result.ErrorCode, result.Message, includeCode: true);
        }

        return onSuccess();
    }

    /// <summary>
    /// Maps a single-item result to <c>404 Not Found</c> for <see cref="ErrorCodes.NotFound"/>,
    /// <c>409 Conflict</c> for <see cref="ErrorCodes.InvalidState"/>,
    /// <c>403 Forbidden</c> for policy/path denials, and <c>400 Bad Request</c> for
    /// all validation errors. Everything else is <c>500 Internal Server Error</c>.
    /// </summary>
    public static IResult ToFailureResult(string errorCode, string message, bool includeCode = false)
    {
        var status = errorCode switch
        {
            ErrorCodes.NotFound => StatusCodes.Status404NotFound,
            ErrorCodes.InvalidState => StatusCodes.Status409Conflict,
            ErrorCodes.PolicyDenied => StatusCodes.Status403Forbidden,
            ErrorCodes.PathOutsideWorkspace => StatusCodes.Status403Forbidden,
            ErrorCodes.ReparsePointRejected => StatusCodes.Status403Forbidden,
            ErrorCodes.TargetBranchNotAllowed => StatusCodes.Status400BadRequest,
            ErrorCodes.InvalidArgument => StatusCodes.Status400BadRequest,
            ErrorCodes.StorageFailed or ErrorCodes.MigrationFailed => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError,
        };

        return Results.Problem(
            statusCode: status,
            title: titleFor(status),
            detail: message,
            extensions: includeCode
                ? new Dictionary<string, object?> { ["errorCode"] = errorCode }
                : new Dictionary<string, object?>());
    }

    private static string titleFor(int status) => status switch
    {
        StatusCodes.Status400BadRequest => "Bad request",
        StatusCodes.Status403Forbidden => "Forbidden",
        StatusCodes.Status404NotFound => "Not found",
        StatusCodes.Status409Conflict => "Conflict",
        StatusCodes.Status413PayloadTooLarge => "Payload too large",
        StatusCodes.Status422UnprocessableEntity => "Unprocessable entity",
        StatusCodes.Status503ServiceUnavailable => "Service unavailable",
        _ => "Internal server error",
    };
}