using Microsoft.AspNetCore.Mvc;
using Steward.Application.Common.Results;

namespace Steward.Api.Common;

internal static class ApplicationErrorExtensions
{
    public static ObjectResult ToProblem(
        this ApplicationError error)
    {
        var (statusCode, title) = error.Type switch
        {
            ErrorType.Validation =>
                (StatusCodes.Status400BadRequest, "Validation failed"),

            ErrorType.NotFound =>
                (StatusCodes.Status404NotFound, "Resource not found"),

            ErrorType.Forbidden =>
                (StatusCodes.Status403Forbidden, "Access forbidden"),

            ErrorType.Conflict =>
                (StatusCodes.Status409Conflict, "Resource conflict"),

            ErrorType.Unauthorized =>
                (StatusCodes.Status401Unauthorized, "Unauthorized"),

            _ => throw new ArgumentOutOfRangeException(nameof(error))
        };

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = error.Message
        };

        problem.Extensions["code"] = error.Code;

        return new ObjectResult(problem)
        {
            StatusCode = statusCode,
            ContentTypes = { "application/problem+json" }
        };
    }
}
