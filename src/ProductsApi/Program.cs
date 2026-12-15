using System.Reflection;
using ProductsApi.Repositories;

namespace ProductsApi;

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
        builder.Services.AddControllers();

        builder.Services.AddSwaggerGen(o =>
        {
            var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            o.IncludeXmlComments(xmlPath);
        });

        builder.Services.AddSingleton<IProductRepository, ProductRepository>();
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
