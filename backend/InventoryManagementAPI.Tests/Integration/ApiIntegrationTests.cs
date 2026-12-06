using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace InventoryManagementAPI.Tests.Integration;

/// <summary>
/// Levanta la API completa en memoria (entorno Production, base de datos en memoria)
/// para probar autenticación, roles, validaciones y conflictos a través de HTTP.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string AdminPassword = "Admin#Prueba2026";
    public const string EmployeePassword = "Empleado#Prueba2026";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("Database:Provider", "InMemory");
        // Cada fábrica usa su propia base en memoria: las clases de prueba corren en paralelo
        builder.UseSetting("Database:Name", $"pruebas-{Guid.NewGuid()}");
        builder.UseSetting("JwtSettings:SecretKey", new string('k', 64));
        builder.UseSetting("Seed:AdminPassword", AdminPassword);
        builder.UseSetting("Seed:EmployeePassword", EmployeePassword);
    }

    /// <summary>Cliente HTTPS con manejo de cookies, como un navegador</summary>
    public HttpClient CreateBrowserClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        HandleCookies = true,
        AllowAutoRedirect = false
    });
}

[CollectionDefinition("Api")]
public class ApiCollection : ICollectionFixture<ApiFactory> { }

[Collection("Api")]
public class ApiIntegrationTests
{
    private readonly ApiFactory _factory;

    public ApiIntegrationTests(ApiFactory factory) => _factory = factory;

    private static async Task<JsonElement> ReadJson(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

    private async Task<(HttpClient Client, string Token)> LoginAsync(string username, string password)
    {
        var client = _factory.CreateBrowserClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { username, password });
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var token = (await ReadJson(response)).GetProperty("token").GetString()!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (client, token);
    }

    private static async Task<JsonElement> GetInventoryItem(HttpClient client, string productName)
    {
        var response = await client.GetAsync("/api/v1/inventory");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await ReadJson(response)).GetProperty("data").EnumerateArray()
            .Single(i => i.GetProperty("productName").GetString() == productName);
    }

    [Fact]
    public async Task Health_RespondsOk()
    {
        var response = await _factory.CreateBrowserClient().GetAsync("/health");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task DemoToken_IsNotAvailableOutsideDevelopment()
    {
        var response = await _factory.CreateBrowserClient().GetAsync("/api/auth/demo-token");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var response = await _factory.CreateBrowserClient()
            .PostAsJsonAsync("/api/auth/login", new { username = "admin", password = "incorrecta" });
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_SetsHttpOnlyStrictRefreshCookie()
    {
        var response = await _factory.CreateBrowserClient()
            .PostAsJsonAsync("/api/auth/login", new { username = "admin", password = ApiFactory.AdminPassword });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var cookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("refresh_token="));
        cookie.Should().ContainEquivalentOf("httponly")
            .And.ContainEquivalentOf("samesite=strict")
            .And.ContainEquivalentOf("secure")
            .And.ContainEquivalentOf("path=/api/auth");
        (await ReadJson(response)).GetProperty("token").GetString().Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Refresh_RenewsSessionUntilLogout()
    {
        var (client, _) = await LoginAsync("empleado", ApiFactory.EmployeePassword);

        var refreshed = await client.PostAsync("/api/auth/refresh", null);
        refreshed.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await ReadJson(refreshed);
        body.GetProperty("token").GetString().Should().NotBeNullOrEmpty();
        body.GetProperty("user").GetProperty("username").GetString().Should().Be("empleado");

        (await client.PostAsync("/api/auth/logout", null)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await client.PostAsync("/api/auth/refresh", null)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_WithoutCookie_Returns401()
    {
        var response = await _factory.CreateBrowserClient().PostAsync("/api/auth/refresh", null);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Inventory_WithoutToken_Returns401()
    {
        var response = await _factory.CreateBrowserClient().GetAsync("/api/v1/inventory");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Adjust_AsEmployee_Returns403()
    {
        var (client, _) = await LoginAsync("empleado", ApiFactory.EmployeePassword);
        var item = await GetInventoryItem(client, "Cable HDMI 2m");

        var response = await client.PostAsJsonAsync("/api/v1/inventory/adjustments", new
        {
            productId = item.GetProperty("productId").GetInt32(),
            newQuantity = 1,
            reason = "Conteo físico"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Adjust_AsAdmin_UpdatesListedStockAndRecordsMovement()
    {
        var (client, _) = await LoginAsync("admin", ApiFactory.AdminPassword);
        var item = await GetInventoryItem(client, "Silla Ergonómica");
        var productId = item.GetProperty("productId").GetInt32();
        var current = item.GetProperty("quantityOnHand").GetInt32();

        var response = await client.PostAsJsonAsync("/api/v1/inventory/adjustments", new
        {
            productId,
            newQuantity = current + 7,
            expectedQuantity = current,
            reason = "Conteo físico",
            notes = "Prueba de integración"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        (await GetInventoryItem(client, "Silla Ergonómica")).GetProperty("quantityOnHand").GetInt32().Should().Be(current + 7);

        var movements = await ReadJson(await client.GetAsync($"/api/v1/inventory/movements?productId={productId}&pageSize=50"));
        movements.GetProperty("data").GetProperty("data").EnumerateArray()
            .Should().Contain(m => m.GetProperty("notes").GetString() == "Prueba de integración");
    }

    [Fact]
    public async Task Adjust_WithStaleExpectedQuantity_Returns409WithCurrentStock()
    {
        var (client, _) = await LoginAsync("admin", ApiFactory.AdminPassword);
        var item = await GetInventoryItem(client, "Mochila para Laptop");
        var current = item.GetProperty("quantityOnHand").GetInt32();

        var response = await client.PostAsJsonAsync("/api/v1/inventory/adjustments", new
        {
            productId = item.GetProperty("productId").GetInt32(),
            newQuantity = 1,
            expectedQuantity = current + 100,
            reason = "Conteo físico"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ReadJson(response)).GetProperty("currentQuantity").GetInt32().Should().Be(current);
    }

    [Fact]
    public async Task Adjust_WithInvalidData_Returns400WithFieldErrors()
    {
        var (client, _) = await LoginAsync("admin", ApiFactory.AdminPassword);

        var response = await client.PostAsJsonAsync("/api/v1/inventory/adjustments", new
        {
            productId = 1,
            newQuantity = -5,
            reason = "x"
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ReadJson(response)).GetProperty("errors").GetArrayLength().Should().BeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public async Task Products_SearchWithPagination_ReturnsPage()
    {
        var (client, _) = await LoginAsync("empleado", ApiFactory.EmployeePassword);

        var response = await client.GetAsync("/api/products?search=laptop&page=1&pageSize=5");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var page = (await ReadJson(response)).GetProperty("data");
        page.GetProperty("items").EnumerateArray().Should().NotBeEmpty()
            .And.OnlyContain(p => p.GetProperty("name").GetString()!.Contains("Laptop", StringComparison.OrdinalIgnoreCase));
        page.GetProperty("pageSize").GetInt32().Should().Be(5);
    }
}
