using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Polly.CircuitBreaker;
using Polly.Timeout;
using Refit;

namespace ApiGateway;

/// <summary>Maps failures of the typed orders client to the gateway's public error contract.</summary>
public sealed class OrdersApiExceptionFilter(ProblemDetailsFactory factory) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.HttpContext.RequestAborted.IsCancellationRequested)
            return;

        var http = context.HttpContext;
        var error = context.Exception;
        if (error is not (ApiException or ApiRequestException or HttpRequestException
            or TimeoutRejectedException or BrokenCircuitException))
            return;

        var failure = error is ApiRequestException { InnerException: { } inner } ? inner : error;
        var problem = failure switch
        {
            ApiException { StatusCode: HttpStatusCode.BadRequest } ex => ValidationError(http, ex),
            ApiException { StatusCode: HttpStatusCode.NotFound } =>
                factory.CreateProblemDetails(http, 404, "Order not found."),
            ApiException { StatusCode: HttpStatusCode.Conflict } =>
                factory.CreateProblemDetails(http, 409, "The order cannot be changed in its current state."),
            ApiException { StatusCode: HttpStatusCode.ServiceUnavailable } or BrokenCircuitException =>
                factory.CreateProblemDetails(http, 503),
            ApiException { StatusCode: HttpStatusCode.GatewayTimeout } or TimeoutRejectedException
                or OperationCanceledException => factory.CreateProblemDetails(http, 504),
            _ => factory.CreateProblemDetails(http, 502)
        };

        context.Result = new ObjectResult(problem)
        {
            StatusCode = problem.Status,
            ContentTypes = { "application/problem+json" }
        };
        context.ExceptionHandled = true;
    }

    private ValidationProblemDetails ValidationError(HttpContext http, ApiException exception)
    {
        var problem = factory.CreateValidationProblemDetails(http, new());
        // Forward field errors only. The gateway supplies its own status, title and trace ID.
        if (string.IsNullOrWhiteSpace(exception.Content)) return problem;

        try
        {
            var validation = JsonSerializer.Deserialize<ValidationProblemDetails>(exception.Content);
            if (validation?.Errors is { } errors)
                problem.Errors = errors;
        }
        catch (JsonException)
        {
            // A malformed error body must not expose the original response.
        }

        return problem;
    }
}
