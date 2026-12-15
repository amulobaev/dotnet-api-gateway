namespace ApiGateway;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        ConfigureServices(builder);

        var app = builder.Build();

        ConfigureApp(app);

        app.Run();
    }

    private static void ConfigureServices(WebApplicationBuilder builder)
    {
        builder.Services.AddProblemDetails();
        builder.Services.AddControllers(options => options.Filters.Add<OrdersApiExceptionFilter>());
        builder.Services.AddSwaggerGen();

        builder.Services.AddOrdersClient(new Uri(builder.Configuration["Services:Orders:BaseUrl"]!));

        builder.Services.AddReverseProxy()
            .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
    }

    private static void ConfigureApp(WebApplication app)
    {
        // Keep error responses in JSON even when a client asks for HTML.
        app.UseExceptionHandler(handler => handler.Run(context =>
            Results.Problem(statusCode: StatusCodes.Status500InternalServerError).ExecuteAsync(context)));
        app.UseStatusCodePages(status =>
            Results.Problem(statusCode: status.HttpContext.Response.StatusCode).ExecuteAsync(status.HttpContext));

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseAuthorization();
        app.MapControllers();
        app.MapReverseProxy();
    }
}
