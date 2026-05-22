using System.Text;
using map_service.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace map_service;

public static class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddControllers();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();

        builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
        var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey));

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = false;
                options.SaveToken = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidAudience = jwtOptions.Audience,
                    IssuerSigningKey = signingKey,
                    ClockSkew = TimeSpan.FromMinutes(1)
                };
            });

        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("MapAdmin", policy => policy.RequireRole("ADMIN", "STAFF", "MAP_ADMIN"));
        });

        builder.Services.AddSingleton(_ => MongoCampusOptions.FromConfig(builder.Configuration));
        builder.Services.AddSingleton<CampusMapStorage>();
        builder.Services.AddSingleton<RouteGeoJsonSource>();
        builder.Services.AddSingleton<MapGraph>(serviceProvider =>
        {
            var routeSource = serviceProvider.GetRequiredService<RouteGeoJsonSource>();
            var logger = serviceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("MapGraphBootstrap");
            var source = routeSource.ReadWithMetadata();
            return MapLoader.LoadGraphFromGeoJson(source.Json, logger, source.SourceName);
        });
        builder.Services.AddSingleton<PathfindingService>();
        builder.Services.AddSingleton<MapAdminService>();

        var app = builder.Build();

        app.UseSwagger();
        app.UseSwaggerUI();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.Run();
    }
}
