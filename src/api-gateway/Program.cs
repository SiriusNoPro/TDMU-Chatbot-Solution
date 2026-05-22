using api_gateway.Services;

namespace api_gateway;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddControllers();
        builder.Services.AddHttpClient();
        builder.Services.AddSwaggerGen();
        builder.Services.AddSingleton<GatewayJsonStore>();

        var app = builder.Build();

        app.UseSwagger();
        app.UseSwaggerUI();

        app.UseDefaultFiles();
        app.UseStaticFiles();

        app.MapControllers();
        app.MapFallbackToFile("index.html");

        app.Run();
    }
}
