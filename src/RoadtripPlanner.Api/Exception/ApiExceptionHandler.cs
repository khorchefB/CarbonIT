using Microsoft.AspNetCore.Diagnostics;
using RoadtripPlanner.Application.Exception;
using RoadtripPlanner.Domain.Exception;

namespace RoadtripPlanner.Api.Exception;
public sealed class ApiExceptionHandler(IProblemDetailsService problems, ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, global::System.Exception exception, CancellationToken cancellationToken)
    {
        if (context.RequestAborted.IsCancellationRequested) return false;
        var (status, code, title) = exception switch
        {
            InvalidUserHeaderException => (400, "INVALID_USER_HEADER", "Invalid user header"),
            InvalidCountryCodeException => (400, "INVALID_COUNTRY_CODE", "Invalid country code"),
            InvalidPaginationException => (400, "INVALID_PAGINATION", "Invalid pagination"),
            UnknownCountriesException => (422, "UNKNOWN_COUNTRIES", "Unknown countries"),
            DuplicateCountryException => (409, "DUPLICATE_COUNTRY", "Duplicate country"),
            RoadtripConcurrencyException => (409, "ROADTRIP_CONFLICT", "Roadtrip concurrency conflict"),
            _ => (500, "INTERNAL_ERROR", "An unexpected error occurred")
        };
        if (status == 500) logger.LogError(exception, "Unexpected API error");
        context.Response.StatusCode = status;
        var problem = new ProblemDetails { Status = status, Title = title, Detail = status == 500 ? null : exception.Message };
        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = context.TraceIdentifier;
        if (!await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem }))
        {
            await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken: cancellationToken);
        }
        return true;
    }
}
