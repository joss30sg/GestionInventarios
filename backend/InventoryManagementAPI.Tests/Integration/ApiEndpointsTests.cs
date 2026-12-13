using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace InventoryManagementAPI.Tests.Integration;

/// <summary>
/// Recorre por HTTP los endpoints de productos, inventario, reportes, notificaciones y registro
/// con la API completa en memoria. Cada prueba crea sus propios productos para no depender de las demás.
/// </summary>
[Collection("Api")]
public class ApiEndpointsTests
{
    private readonly ApiFactory _factory;

    public ApiEndpointsTests(ApiFactory factory) => _factory = factory;

    private static async Task<JsonElement> ReadJson(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

    private async Task<HttpClient> LoginAsync(string username, string password)
    {
        var client = _factory.CreateBrowserClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { username, password });
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var token = (await ReadJson(response)).GetProperty("token").GetString()!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private Task<HttpClient> AdminAsync() => LoginAsync("admin", ApiFactory.AdminPassword);
    private Task<HttpClient> EmployeeAsync() => LoginAsync("empleado", ApiFactory.EmployeePassword);

    private static async Task<int> CreateProductAsync(HttpClient admin, int quantity = 20)
    {
        var response = await admin.PostAsJsonAsync("/api/products", new
        {
            name = $"Producto {Guid.NewGuid():N}"[..30],
            description = "Creado por una prueba de integración",
            price = 49.90m,
            quantity,
            category = "Pruebas"
        });
        response.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.Created);
        return (await ReadJson(response)).GetProperty("data").GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task Products_Crud_CreaConsultaActualizaYElimina()
    {
        var admin = await AdminAsync();
        var id = await CreateProductAsync(admin);

        var get = await admin.GetAsync($"/api/products/{id}");
        get.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadJson(get)).GetProperty("data").GetProperty("category").GetString().Should().Be("Pruebas");

        var update = await admin.PutAsJsonAsync($"/api/products/{id}", new
        {
            name = "Producto actualizado",
            description = "Descripción nueva",
            price = 59.90m,
            quantity = 20,
            category = "Pruebas"
        });
        update.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadJson(update)).GetProperty("data").GetProperty("name").GetString().Should().Be("Producto actualizado");

        (await admin.DeleteAsync($"/api/products/{id}")).StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.NoContent);
        (await admin.GetAsync($"/api/products/{id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Products_ListaSinPaginacionYConFiltroDeCategoria()
    {
        var employee = await EmployeeAsync();

        (await employee.GetAsync("/api/products")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await employee.GetAsync("/api/products?category=Pruebas&page=1&pageSize=5")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Products_ErroresDeValidacionYPermisos()
    {
        var admin = await AdminAsync();
        var employee = await EmployeeAsync();

        var invalid = await admin.PostAsJsonAsync("/api/products", new { name = "X", description = "", price = 0, quantity = -1, category = "" });
        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var forbidden = await employee.PostAsJsonAsync("/api/products", new { name = "Prohibido", description = "", price = 10, quantity = 1, category = "Pruebas" });
        forbidden.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await admin.GetAsync("/api/products/999999")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await admin.PutAsJsonAsync("/api/products/999999", new { name = "No existe", description = "", price = 10, quantity = 1, category = "Pruebas" }))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await admin.DeleteAsync("/api/products/999999")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Inventory_ConsultasPorProductoYAlertas()
    {
        var admin = await AdminAsync();
        var id = await CreateProductAsync(admin, quantity: 12);

        var byProduct = await admin.GetAsync($"/api/v1/inventory/products/{id}");
        byProduct.StatusCode.Should().Be(HttpStatusCode.OK);

        var available = await admin.GetAsync($"/api/v1/inventory/products/{id}/available");
        available.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadJson(available)).GetProperty("available").GetInt32().Should().Be(12);

        (await admin.GetAsync("/api/v1/inventory/products/999999")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await admin.GetAsync("/api/v1/inventory/alerts")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Inventory_MovimientosDeEntradaYSalida_ActualizanElStock()
    {
        var admin = await AdminAsync();
        var id = await CreateProductAsync(admin, quantity: 10);

        var purchase = await admin.PostAsJsonAsync("/api/v1/inventory/movements", new { productId = id, movementType = "Purchase", quantity = 5, notes = "Compra de prueba" });
        purchase.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.Created);

        var sale = await admin.PostAsJsonAsync("/api/v1/inventory/movements", new { productId = id, movementType = "Sale", quantity = 3, notes = "Venta de prueba" });
        sale.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.Created);

        var available = await admin.GetAsync($"/api/v1/inventory/products/{id}/available");
        (await ReadJson(available)).GetProperty("available").GetInt32().Should().Be(12);

        var filtered = await admin.GetAsync($"/api/v1/inventory/movements?productId={id}&movementType=Sale&fromDate=2020-01-01&toDate=2100-01-01&page=1&pageSize=10");
        filtered.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Inventory_MovimientosInvalidos_SonRechazados()
    {
        var admin = await AdminAsync();
        var id = await CreateProductAsync(admin, quantity: 2);

        var invalidType = await admin.PostAsJsonAsync("/api/v1/inventory/movements", new { productId = id, movementType = "Regalo", quantity = 1, notes = "" });
        invalidType.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var tooMuch = await admin.PostAsJsonAsync("/api/v1/inventory/movements", new { productId = id, movementType = "Sale", quantity = 50, notes = "Más de lo disponible" });
        tooMuch.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ReadJson(tooMuch)).GetProperty("message").GetString().Should().Contain("Stock insuficiente");

        var damage = await admin.PostAsJsonAsync("/api/v1/inventory/movements", new { productId = id, movementType = "Damage", quantity = 3, notes = "Merma mayor al stock" });
        damage.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // El stock no cambió: las salidas rechazadas no lo dejan en negativo
        var available = await admin.GetAsync($"/api/v1/inventory/products/{id}/available");
        (await ReadJson(available)).GetProperty("available").GetInt32().Should().Be(2);

        var missingProduct = await admin.PostAsJsonAsync("/api/v1/inventory/movements", new { productId = 999999, movementType = "Purchase", quantity = 1, notes = "" });
        missingProduct.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Inventory_ActualizarNivelesDeReorden()
    {
        var admin = await AdminAsync();
        var id = await CreateProductAsync(admin);

        var ok = await admin.PatchAsJsonAsync($"/api/v1/inventory/products/{id}/reorder-levels", new { productId = id, reorderLevel = 5, reorderQuantity = 15 });
        ok.StatusCode.Should().Be(HttpStatusCode.OK);

        var invalid = await admin.PatchAsJsonAsync($"/api/v1/inventory/products/{id}/reorder-levels", new { productId = id, reorderLevel = 20, reorderQuantity = 5 });
        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var missing = await admin.PatchAsJsonAsync("/api/v1/inventory/products/999999/reorder-levels", new { productId = 999999, reorderLevel = 1, reorderQuantity = 2 });
        ((int)missing.StatusCode).Should().BeInRange(400, 499);
    }

    [Fact]
    public async Task Reports_ResumenStockBajoYPdf()
    {
        var admin = await AdminAsync();
        await CreateProductAsync(admin, quantity: 0);

        (await admin.GetAsync("/api/reports/low-stock")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await admin.GetAsync("/api/reports/summary")).StatusCode.Should().Be(HttpStatusCode.OK);

        var pdf = await admin.GetAsync("/api/reports/low-stock-pdf");
        pdf.StatusCode.Should().Be(HttpStatusCode.OK);
        pdf.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
        (await pdf.Content.ReadAsByteArrayAsync()).Take(4).Should().Equal((byte)'%', (byte)'P', (byte)'D', (byte)'F');

        (await _factory.CreateBrowserClient().GetAsync("/api/reports/health")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Reports_SoloParaAdministradores()
    {
        var employee = await EmployeeAsync();

        (await employee.GetAsync("/api/reports/summary")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Notifications_AlertasDeStockBajoYHealth()
    {
        var employee = await EmployeeAsync();

        (await employee.GetAsync("/api/notifications/low-stock")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await _factory.CreateBrowserClient().GetAsync("/api/notifications/health")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Auth_RegistroPerfilYErrores()
    {
        var client = _factory.CreateBrowserClient();
        var username = $"user{Guid.NewGuid():N}"[..16];
        const string password = "Prueba#2026x";

        var register = await client.PostAsJsonAsync("/api/auth/register", new { username, email = $"{username}@pruebas.pe", password, role = "Admin" });
        register.StatusCode.Should().Be(HttpStatusCode.OK);

        var duplicate = await client.PostAsJsonAsync("/api/auth/register", new { username, email = $"{username}@pruebas.pe", password });
        duplicate.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var empty = await client.PostAsJsonAsync("/api/auth/register", new { username = "", email = "", password = "" });
        empty.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var user = await LoginAsync(username, password);
        var profile = await user.GetAsync("/api/auth/profile");
        profile.StatusCode.Should().Be(HttpStatusCode.OK);
        // El registro público nunca crea administradores, aunque se pida ese rol
        (await profile.Content.ReadAsStringAsync()).Should().NotContain("\"Admin\"");

        (await _factory.CreateBrowserClient().GetAsync("/api/auth/profile")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _factory.CreateBrowserClient().PostAsync("/api/auth/refresh", null)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
