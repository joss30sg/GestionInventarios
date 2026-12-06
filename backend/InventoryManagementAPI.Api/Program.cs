using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using FluentValidation;
using Serilog;
using InventoryManagementAPI.Application.Interfaces;
using InventoryManagementAPI.Application.Validators.Auth;
using InventoryManagementAPI.Infrastructure.Data;
using InventoryManagementAPI.Infrastructure.Security;
using InventoryManagementAPI.Infrastructure.Services;
using InventoryManagementAPI.Infrastructure.Mapping;
using InventoryManagementAPI.Api.Middleware;
using InventoryManagementAPI.Api.Extensions;
using InventoryManagementAPI.Infrastructure.Hubs;

var builder = WebApplication.CreateBuilder(args);

// Plataformas como Render indican el puerto en la variable PORT
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://+:{port}");
}

// En contenedores (Render, Docker) los logs se leen de la consola; el archivo solo es útil en desarrollo
var loggerConfiguration = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console();
if (builder.Environment.IsDevelopment())
{
    loggerConfiguration.WriteTo.File("logs/inventory-.txt", rollingInterval: RollingInterval.Day);
}
Log.Logger = loggerConfiguration.CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddApplicationServices(builder.Configuration);
builder.Services.AddScoped<IInventoryNotificationService, InventoryNotificationService>();

// Orígenes extra (por ejemplo, la URL del frontend desplegado) en Cors__AllowedOrigins, separados por coma
var allowedOrigins = new[] { "http://localhost:3000", "http://localhost:3001", "http://localhost:5173" }
    .Concat((builder.Configuration["Cors:AllowedOrigins"] ?? "")
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(origin => origin.TrimEnd('/')))
    .ToArray();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

builder.Services.AddHealthChecks();

var app = builder.Build();

await app.ApplyDatabaseMigrationsAsync();
app.UseApplicationPipeline();
app.Run();

// Permite que las pruebas de integración levanten la API con WebApplicationFactory<Program>
public partial class Program { }
