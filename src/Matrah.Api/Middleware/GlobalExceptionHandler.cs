using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Matrah.Api.Middleware;

public sealed partial class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is DbUpdateConcurrencyException or DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } })
        {
            httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
            await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Kayıt Çakışması",
                Detail = "Aynı kodla bir kayıt var veya kayıt başka bir işlem tarafından değiştirildi.",
                Instance = httpContext.Request.Path,
                Extensions = { ["errorCode"] = "Storage.Conflict", ["traceId"] = httpContext.TraceIdentifier }
            }, cancellationToken);
            return true;
        }

        LogUnhandledException(logger, httpContext.TraceIdentifier, exception);

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "Sunucu Hatası",
            Detail = environment.IsDevelopment()
                ? exception.Message
                : "İşlem sırasında beklenmeyen bir hata oluştu.",
            Instance = httpContext.Request.Path,
            Extensions =
            {
                ["traceId"] = httpContext.TraceIdentifier,
                ["errorCode"] = "Server.UnexpectedError"
            }
        };

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        return true;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Beklenmeyen sunucu hatası. TraceId: {TraceId}")]
    private static partial void LogUnhandledException(ILogger logger, string traceId, Exception exception);
}
