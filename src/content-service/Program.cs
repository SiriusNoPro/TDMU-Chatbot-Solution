using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using content_service.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi.Models;

namespace content_service;

public class Program
{
    public static void Main(string[] args)
    {
        JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddControllers();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "content-service", Version = "v1" });
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Enter JWT Bearer token only"
            });
            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });
        });

        builder.Services.AddSingleton(DatabaseOptions.FromConfig(builder.Configuration));
        builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
        builder.Services.Configure<CloudinaryOptions>(options =>
        {
            builder.Configuration.GetSection(CloudinaryOptions.SectionName).Bind(options);
            options.CloudName = builder.Configuration["CLOUDINARY_CLOUD_NAME"] ?? options.CloudName;
            options.ApiKey = builder.Configuration["CLOUDINARY_API_KEY"] ?? options.ApiKey;
            options.ApiSecret = builder.Configuration["CLOUDINARY_API_SECRET"] ?? options.ApiSecret;
            options.Folder = builder.Configuration["CLOUDINARY_FOLDER"] ?? options.Folder;
        });

        builder.Services.AddHttpClient<CloudinaryUploadService>();
        builder.Services.AddScoped<ContentRepository>();
        builder.Services.AddSingleton<DatabaseSchemaInitializer>();

        var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = BuildValidationParameters(jwtOptions);
            });

        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("ContentAdmin", policy =>
                policy.RequireAssertion(context =>
                {
                    var roles = context.User.FindAll(ClaimTypes.Role).Select(static claim => claim.Value)
                        .Concat(context.User.FindAll("role").Select(static claim => claim.Value))
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);
                    return roles.Contains("ADMIN") || roles.Contains("STAFF") || roles.Contains("CONTENT_ADMIN");
                }));
        });

        var app = builder.Build();

        using (var scope = app.Services.CreateScope())
        {
            var initializer = scope.ServiceProvider.GetRequiredService<DatabaseSchemaInitializer>();
            initializer.EnsureCreatedAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllers();

        app.Run();
    }

    private static Microsoft.IdentityModel.Tokens.TokenValidationParameters BuildValidationParameters(JwtOptions options)
    {
        var key = System.Text.Encoding.UTF8.GetBytes(options.SecretKey);
        return new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = options.Issuer,
            ValidateAudience = true,
            ValidAudience = options.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(key),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
    }
}
