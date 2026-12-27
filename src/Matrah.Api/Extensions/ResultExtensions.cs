using Matrah.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace Matrah.Api.Extensions;

public static class ResultExtensions
{
    public static IActionResult ToActionResult<T>(this Result<T> result, HttpContext httpContext)
    {
        if (result.IsSuccess)
            return new OkObjectResult(result.Value);

        return BuildProblem(result.Error!, httpContext);
    }

    public static IActionResult ToCreatedActionResult<T>(
        this Result<T> result,
        string actionName,
        HttpContext httpContext)
    {
        if (result.IsSuccess)
            return new CreatedAtActionResult(actionName, null, null, result.Value);

        return BuildProblem(result.Error!, httpContext);
    }

    public static IActionResult ToActionResult(this Result result, HttpContext httpContext)
    {
        if (result.IsSuccess)
            return new NoContentResult();

        return BuildProblem(result.Error!, httpContext);
    }

    private static ObjectResult BuildProblem(DomainError error, HttpContext httpContext)
    {
        var (statusCode, title) = error.Kind switch
        {
            ErrorKind.Validation => (StatusCodes.Status422UnprocessableEntity, "Doğrulama Hatası"),
            ErrorKind.NotFound => (StatusCodes.Status404NotFound, "Kayıt Bulunamadı"),
            ErrorKind.Conflict => (StatusCodes.Status409Conflict, "Çakışma Hatası"),
            ErrorKind.Unauthorized => (StatusCodes.Status401Unauthorized, "Yetkisiz Erişim"),
            ErrorKind.Forbidden => (StatusCodes.Status403Forbidden, "Erişim Engellendi"),
            _ => (StatusCodes.Status500InternalServerError, "Sunucu Hatası")
        };

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = error.Message,
            Instance = httpContext.Request.Path,
            Extensions =
            {
                ["errorCode"] = error.Code,
                ["traceId"] = httpContext.TraceIdentifier
            }
        };

        return new ObjectResult(problem) { StatusCode = statusCode };
    }
}
