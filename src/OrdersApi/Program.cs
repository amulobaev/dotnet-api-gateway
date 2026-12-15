using System.Reflection;
using System.Text.Json.Serialization;
using OrdersApi.Repositories;

namespace OrdersApi;

internal class Program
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
        builder.Services.AddControllers()
            .AddJsonOptions(o =>
                o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        builder.Services.AddSwaggerGen(o =>
            {
                var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                o.IncludeXmlComments(xmlPath);
                o.CustomOperationIds(e => e.ActionDescriptor.RouteValues["action"]);
            });

        builder.Services.AddSingleton<IOrderRepository, OrderRepository>();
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
    }
}
