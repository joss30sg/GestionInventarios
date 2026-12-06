using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace InventoryManagementAPI.Tests.Integration;

/// <summary>API como en la demo pública: token de demostración habilitado (rol Empleado)</summary>
public class DemoTokenFactory : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Demo:EnableDemoToken", "true");
    }
}

public class DemoTokenTests : IClassFixture<DemoTokenFactory>
{
    private readonly DemoTokenFactory _factory;

    public DemoTokenTests(DemoTokenFactory factory) => _factory = factory;

    private async Task<HttpClient> ClientWithDemoTokenAsync()
    {
        var client = _factory.CreateBrowserClient();
        var response = await client.GetAsync("/api/auth/demo-token");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        body.GetProperty("role").GetString().Should().Be("Employee");
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body.GetProperty("token").GetString());
        return client;
    }

    [Fact]
    public async Task DemoToken_PermiteConsultar()
    {
        var client = await ClientWithDemoTokenAsync();

        (await client.GetAsync("/api/v1/inventory")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await client.GetAsync("/api/products")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task DemoToken_NoPermiteModificar()
    {
        var client = await ClientWithDemoTokenAsync();

        var adjust = await client.PostAsJsonAsync("/api/v1/inventory/adjustments",
            new { productId = 1, newQuantity = 0, reason = "Intento sin permiso" });
        var create = await client.PostAsJsonAsync("/api/products",
            new { name = "X", description = "X", price = 1, quantity = 1, category = "X" });
        var delete = await client.DeleteAsync("/api/products/1");

        adjust.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        create.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        delete.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
