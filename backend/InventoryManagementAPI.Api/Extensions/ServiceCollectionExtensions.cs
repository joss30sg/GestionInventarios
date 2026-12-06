using System.Security.Cryptography;
using Serilog;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using FluentValidation;
using FluentValidation.AspNetCore;
using InventoryManagementAPI.Application.Interfaces;
using InventoryManagementAPI.Application.Validators.Auth;
using InventoryManagementAPI.Infrastructure.Data;
using InventoryManagementAPI.Infrastructure.Security;
using InventoryManagementAPI.Infrastructure.Services;

namespace InventoryManagementAPI.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddDatabaseServices(configuration)
            .AddAuthenticationServices(configuration)
            .AddValidationServices()
            .AddBusinessServices()
            .AddSwaggerServices();

        return services;
    }

    private static IServiceCollection AddDatabaseServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Database__Provider elige la base: SqlServer (por defecto), PostgreSQL o InMemory.
        // InMemory permite desplegar una demo sin base de datos; los datos se pierden al reiniciar.
        var provider = configuration["Database:Provider"] ?? "SqlServer";
        if (string.Equals(provider, "InMemory", StringComparison.OrdinalIgnoreCase))
        {
            Log.Warning("[DB] Usando base de datos en memoria: los datos se pierden al reiniciar");
            var databaseName = configuration["Database:Name"] ?? "InventoryManagementDB";
            services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(databaseName));
            return services;
        }

        if (string.Equals(provider, "PostgreSQL", StringComparison.OrdinalIgnoreCase))
        {
            var postgresConnection = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("ConnectionStrings__DefaultConnection es obligatorio con PostgreSQL");
            Log.Information("[DB] Usando PostgreSQL");
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(postgresConnection, npgsql => npgsql.EnableRetryOnFailure(3)));
            return services;
        }

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionString 'DefaultConnection' no configurada en appsettings.json");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.CommandTimeout(30);
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null);
            }));

        return services;
    }

    private static IServiceCollection AddAuthenticationServices(this IServiceCollection services, IConfiguration configuration)
    {
        var jwtSettings = configuration.GetSection("JwtSettings");
        
        // La clave se define con JwtSettings__SecretKey (variable de entorno o user-secrets).
        // Si falta, se usa una clave aleatoria temporal: los tokens dejan de valer al reiniciar.
        var secretKey = jwtSettings.GetValue<string>("SecretKey");
        if (string.IsNullOrWhiteSpace(secretKey))
        {
            secretKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
            Log.Warning("[JWT] JwtSettings__SecretKey no está definido; se generó una clave temporal para esta ejecución");
        }
        else if (secretKey.Length < 32)
        {
            throw new InvalidOperationException("JwtSettings:SecretKey debe tener al menos 32 caracteres");
        }
        
        var issuer = jwtSettings.GetValue<string>("Issuer") ?? "InventoryManagementAPI";
        var audience = jwtSettings.GetValue<string>("Audience") ?? "OrderManagementClient";
        var expirationMinutes = jwtSettings.GetValue<int?>("ExpirationMinutes") ?? 60;

        services.AddSingleton<IJwtTokenService>(provider =>
            new JwtTokenService(secretKey, issuer, audience, expirationMinutes));
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                    ValidateIssuer = true,
                    ValidIssuer = issuer,
                    ValidateAudience = true,
                    ValidAudience = audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };

                // Los WebSockets del navegador no permiten cabeceras: SignalR envía el token en la query string
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                        {
                            context.Token = accessToken;
                        }
                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization();

        return services;
    }

    private static IServiceCollection AddValidationServices(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<UserRegisterValidator>();
        services.AddValidatorsFromAssemblyContaining<UserLoginValidator>();

        return services;
    }

    private static IServiceCollection AddBusinessServices(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IReportService, ReportService>();

        return services;
    }

    private static IServiceCollection AddSwaggerServices(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            // Información general de la API
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "📦 Inventory Management API",
                Version = "v1.0.0",
                Description = "API REST profesional para gestión integral de inventarios"
            });

            // Documentación XML desde comentarios del código
            var xmlFile = Path.Combine(AppContext.BaseDirectory, "InventoryManagementAPI.Api.xml");
            if (File.Exists(xmlFile))
            {
                options.IncludeXmlComments(xmlFile);
            }

            // Configuración de autenticación Bearer JWT
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Ingresa el token JWT"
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

            // Ordenar endpoints por tags
            options.TagActionsBy(api =>
            {
                if (api.GroupName != null)
                {
                    return new[] { api.GroupName };
                }

                var controllerActionDescriptor = api.ActionDescriptor as Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor;
                return new[] { controllerActionDescriptor?.ControllerName ?? "Unknown" };
            });
        });

        return services;
    }
}
