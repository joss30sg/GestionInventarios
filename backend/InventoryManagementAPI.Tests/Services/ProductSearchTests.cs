using Xunit;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using InventoryManagementAPI.Application.Interfaces;
using InventoryManagementAPI.Domain.Entities;
using InventoryManagementAPI.Infrastructure.Data;
using InventoryManagementAPI.Infrastructure.Services;

namespace InventoryManagementAPI.Tests.Services;

public class ProductSearchTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly ProductService _service;

    public ProductSearchTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"ProductSearchDb_{Guid.NewGuid()}")
            .Options;
        _context = new ApplicationDbContext(options);
        _service = new ProductService(_context, new Mock<ILogger<ProductService>>().Object, new Mock<IInventoryNotificationService>().Object);

        var names = new[] { "Laptop HP", "Laptop Dell", "Monitor LG", "Mouse Logitech", "Teclado Logitech" };
        for (var i = 0; i < names.Length; i++)
        {
            _context.Products.Add(new Product
            {
                Name = names[i],
                Category = names[i].StartsWith("Laptop") || names[i].StartsWith("Monitor") ? "Electrónica" : "Periféricos",
                Price = 10m,
                Quantity = 5,
                IsActive = true
            });
        }
        _context.Products.Add(new Product { Name = "Laptop antigua", Category = "Electrónica", Price = 1m, Quantity = 1, IsActive = false });
        _context.SaveChanges();
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    [Fact]
    public async Task SearchProductsAsync_FiltersByNameIgnoringCaseAndSkipsInactive()
    {
        var result = await _service.SearchProductsAsync("LAPTOP", null, 1, 10);

        result.Items.Select(p => p.Name).Should().Equal("Laptop Dell", "Laptop HP");
        result.TotalItems.Should().Be(2);
    }

    [Fact]
    public async Task SearchProductsAsync_FiltersByCategory()
    {
        var result = await _service.SearchProductsAsync("logi", "Periféricos", 1, 10);

        result.Items.Select(p => p.Name).Should().Equal("Mouse Logitech", "Teclado Logitech");
    }

    [Fact]
    public async Task SearchProductsAsync_PaginatesInOrder()
    {
        var page2 = await _service.SearchProductsAsync(null, null, 2, 2);

        page2.Items.Select(p => p.Name).Should().Equal("Monitor LG", "Mouse Logitech");
        page2.TotalItems.Should().Be(5);
        page2.TotalPages.Should().Be(3);
    }

    [Fact]
    public async Task SearchProductsAsync_ClampsInvalidPageValues()
    {
        var result = await _service.SearchProductsAsync(null, null, 0, 500);

        result.Page.Should().Be(1);
        result.PageSize.Should().Be(100);
    }
}
