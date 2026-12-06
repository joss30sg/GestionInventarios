using Xunit;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using InventoryManagementAPI.Application.DTOs.Inventory;
using InventoryManagementAPI.Application.Exceptions;
using InventoryManagementAPI.Domain.Entities;
using InventoryManagementAPI.Infrastructure.Data;
using InventoryManagementAPI.Infrastructure.Services;

namespace InventoryManagementAPI.Tests.Services;

public class InventoryServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly InventoryService _service;

    public InventoryServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: $"InventoryTestDb_{Guid.NewGuid()}")
            .Options;

        _context = new ApplicationDbContext(options);
        _service = new InventoryService(_context, new Mock<ILogger<InventoryService>>().Object);

        _context.Products.Add(new Product { Id = 1, Name = "Laptop", Quantity = 10, Price = 1500m, Category = "Electrónica", IsActive = true });
        _context.SaveChanges();
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    private static CreateInventoryAdjustmentRequest Adjustment(int newQuantity) => new()
    {
        ProductId = 1,
        NewQuantity = newQuantity,
        Reason = "Conteo físico",
        Notes = "Prueba"
    };

    [Fact]
    public async Task AdjustInventoryAsync_UpdatesProductQuantityAndRecordsMovement()
    {
        var result = await _service.AdjustInventoryAsync(Adjustment(7), "admin");

        result.PreviousQuantity.Should().Be(10);
        result.NewQuantity.Should().Be(7);
        result.AdjustmentQuantity.Should().Be(-3);
        (await _context.Products.FindAsync(1))!.Quantity.Should().Be(7);

        var movement = await _context.StockMovements.SingleAsync();
        movement.Type.Should().Be(MovementType.Adjustment);
        movement.BalanceBefore.Should().Be(10);
        movement.BalanceAfter.Should().Be(7);
        movement.AdjustmentReason.Should().Be("Conteo físico");
    }

    [Fact]
    public async Task AdjustInventoryAsync_WithInventoryRecord_ListsProductQuantityAndRecordsCount()
    {
        _context.Inventories.Add(new Inventory { ProductId = 1, ReorderLevel = 5 });
        await _context.SaveChangesAsync();

        await _service.AdjustInventoryAsync(Adjustment(25), "admin");

        var inventory = await _context.Inventories.SingleAsync(i => i.ProductId == 1);
        inventory.LastCountedAt.Should().NotBeNull();

        var listed = (await _service.GetAllInventoriesAsync()).Single(i => i.ProductId == 1);
        listed.QuantityOnHand.Should().Be(25);
        listed.Status.Should().Be("OK");
    }

    [Fact]
    public async Task AdjustInventoryAsync_WithoutInventoryRecord_IsReflectedInList()
    {
        await _service.AdjustInventoryAsync(Adjustment(0), "admin");

        var listed = (await _service.GetAllInventoriesAsync()).Single(i => i.ProductId == 1);
        listed.QuantityOnHand.Should().Be(0);
        listed.Status.Should().Be("OUT_OF_STOCK");
    }

    [Fact]
    public async Task AdjustInventoryAsync_WithUnknownProduct_Throws()
    {
        var request = Adjustment(5);
        request.ProductId = 999;

        var act = () => _service.AdjustInventoryAsync(request, "admin");

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task CreateStockMovementAsync_Sale_IsReflectedInInventoryList()
    {
        _context.Inventories.Add(new Inventory { ProductId = 1, ReorderLevel = 5, QuantityReserved = 2 });
        await _context.SaveChangesAsync();

        await _service.CreateStockMovementAsync(
            new CreateStockMovementRequest { ProductId = 1, MovementType = "sale", Quantity = 4 }, "admin");

        (await _context.Products.FindAsync(1))!.Quantity.Should().Be(6);
        var listed = (await _service.GetAllInventoriesAsync()).Single(i => i.ProductId == 1);
        listed.QuantityOnHand.Should().Be(6);
        listed.AvailableQuantity.Should().Be(4);
        (await _context.Inventories.SingleAsync(i => i.ProductId == 1)).LastMovementAt.Should().NotBeNull();
    }

    [Fact]
    public async Task AdjustInventoryAsync_WhenStockChangedSinceRead_ThrowsConflictWithoutSaving()
    {
        var request = Adjustment(20);
        request.ExpectedQuantity = 8;

        var act = () => _service.AdjustInventoryAsync(request, "admin");

        var conflict = await act.Should().ThrowAsync<StockConflictException>();
        conflict.Which.CurrentQuantity.Should().Be(10);
        (await _context.Products.FindAsync(1))!.Quantity.Should().Be(10);
        _context.StockMovements.Should().BeEmpty();
    }

    [Fact]
    public async Task AdjustInventoryAsync_WhenExpectedQuantityMatches_Saves()
    {
        var request = Adjustment(20);
        request.ExpectedQuantity = 10;

        var result = await _service.AdjustInventoryAsync(request, "admin");

        result.NewQuantity.Should().Be(20);
    }

    [Fact]
    public async Task ReserveStockAsync_UsesProductQuantity()
    {
        _context.Inventories.Add(new Inventory { ProductId = 1, ReorderLevel = 5, QuantityReserved = 7 });
        await _context.SaveChangesAsync();

        (await _service.ReserveStockAsync(1, 4)).Should().BeFalse();
        (await _service.ReserveStockAsync(1, 3)).Should().BeTrue();
        (await _service.HasSufficientStockAsync(1, 1)).Should().BeFalse();
    }
}
