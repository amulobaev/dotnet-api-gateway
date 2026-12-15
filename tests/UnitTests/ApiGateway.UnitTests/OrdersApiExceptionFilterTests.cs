using System.Net;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Polly.CircuitBreaker;
using Polly.Timeout;
using Refit;
using Xunit;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace ApiGateway.UnitTests;

public class OrdersApiExceptionFilterTests
{
    [Theory]
    [InlineData("application/json")]
    [InlineData("application/problem+json")]
    public async Task BadRequest_ReturnsOnlyFieldErrorsFromTheProvider(string mediaType)
    {
        const string payload = """
            {"status":400,"detail":"Internal details","traceId":"private","errors":{"Lines[0]":["Invalid line."]}}
            """;
        var error = await FromProvider(HttpStatusCode.BadRequest, payload, mediaType);

        var problem = Assert.IsType<ValidationProblemDetails>(Map(error, 400));

        Assert.Equal("Invalid line.", Assert.Single(problem.Errors["Lines[0]"]));
        Assert.Null(problem.Detail);
        Assert.DoesNotContain("private", problem.Extensions.Values);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Internal details")]
    [InlineData("""{"errors":null}""")]
    public async Task BadRequest_HandlesUnstructuredContent(string payload)
    {
        var error = await FromProvider(HttpStatusCode.BadRequest, payload);

        var problem = Assert.IsType<ValidationProblemDetails>(Map(error, 400));

        Assert.Empty(problem.Errors);
        Assert.Null(problem.Detail);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, 404)]
    [InlineData(HttpStatusCode.Conflict, 409)]
    [InlineData(HttpStatusCode.InternalServerError, 502)]
    [InlineData(HttpStatusCode.ServiceUnavailable, 503)]
    [InlineData(HttpStatusCode.GatewayTimeout, 504)]
    public async Task ProviderErrors_UsePublicStatusAndTitle(HttpStatusCode status, int expected)
    {
        var error = await FromProvider(status, """{"title":"Internal details"}""");

        var problem = Assert.IsType<ProblemDetails>(Map(error, expected));

        Assert.NotEqual("Internal details", problem.Title);
        Assert.Null(problem.Detail);
    }

    [Fact]
    public void TransportFailures_ReturnGatewayProblems()
    {
        Map(new HttpRequestException(), 502);
        Map(new BrokenCircuitException(), 503);
        Map(new TimeoutRejectedException(), 504);
    }

    [Fact]
    public void UnrelatedException_FallsThroughToExceptionMiddleware()
    {
        var context = Execute(new InvalidOperationException());

        Assert.False(context.ExceptionHandled);
        Assert.Null(context.Result);
    }

    private static ProblemDetails Map(Exception error, int status)
    {
        var context = Execute(error);
        Assert.True(context.ExceptionHandled);
        var result = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal("application/problem+json", Assert.Single(result.ContentTypes));
        Assert.Equal(status, result.StatusCode);
        var problem = Assert.IsAssignableFrom<ProblemDetails>(result.Value);
        Assert.Equal(status, problem.Status);
        Assert.False(string.IsNullOrWhiteSpace(problem.Title));
        return problem;
    }

    private static ExceptionContext Execute(Exception error)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddControllers();
        using var provider = services.BuildServiceProvider();
        var filter = new OrdersApiExceptionFilter(provider.GetRequiredService<ProblemDetailsFactory>());
        var action = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
        var context = new ExceptionContext(action, []) { Exception = error };
        filter.OnException(context);
        return context;
    }

    private static Task<ApiException> FromProvider(HttpStatusCode status, string body, string mediaType = "application/json") =>
        ApiException.Create(
            new HttpRequestMessage(HttpMethod.Post, "/api/orders"),
            HttpMethod.Post,
            new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, mediaType) },
            new RefitSettings());
}
