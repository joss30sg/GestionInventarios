using System.Security.Cryptography;
using InventoryManagementAPI.Domain.Entities;
using InventoryManagementAPI.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryManagementAPI.Infrastructure.Data;

/// <summary>
/// Clase de semilla de datos para llenar la base de datos.
/// Crea solo los usuarios: Admin y Empleado
/// </summary>
public static class DatabaseSeeder
{
    /// <summary>
    /// Siembra datos iniciales en la base de datos.
    /// Crea los usuarios: admin y empleado
    /// </summary>
    public static async Task SeedAsync(
        ApplicationDbContext context,
        ILogger logger,
        string? adminPassword = null,
        string? employeePassword = null)
    {
        try
        {
            // Limpiar usuarios existentes
            if (await context.Users.AnyAsync())
            {
                logger.LogInformation("[BD] Limpiando usuarios existentes...");
                var existingUsers = context.Users.ToList();
                context.Users.RemoveRange(existingUsers);
                await context.SaveChangesAsync();
            }

            logger.LogInformation("[SEEDING] Creando usuarios del sistema...");

            // Las contraseñas vienen de configuración (Seed__AdminPassword, Seed__EmployeePassword).
            // Si no se definen, se generan aleatorias y se muestran una vez en el log.
            var adminPass = ResolvePassword(adminPassword, "admin", "Seed__AdminPassword", logger);
            var employeePass = ResolvePassword(employeePassword, "empleado", "Seed__EmployeePassword", logger);

            // Crear usuarios
            var users = new List<User>
            {
                // Administrador del sistema
                new User
                {
                    Username = "admin",
                    Email = "admin@inventory.local",
                    PasswordHash = PasswordHasher.Hash(adminPass),
                    Role = UserRole.Admin,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                // Usuario Empleado
                new User
                {
                    Username = "empleado",
                    Email = "empleado@inventory.local",
                    PasswordHash = PasswordHasher.Hash(employeePass),
                    Role = UserRole.Employee,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                }
            };

            context.Users.AddRange(users);
            await context.SaveChangesAsync();

            logger.LogInformation("[OK] Usuarios creados correctamente");

            // Crear productos de ejemplo
            if (!await context.Products.AnyAsync())
            {
                logger.LogInformation("[SEEDING] Creando productos de ejemplo...");

                var products = new List<Product>
                {
                    new Product { Name = "Laptop HP ProBook", Description = "Laptop empresarial 14 pulgadas, 16GB RAM, 512GB SSD", Price = 3499.99m, Quantity = 25, Category = "Electrónica", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "Monitor Samsung 27\"", Description = "Monitor LED Full HD 27 pulgadas", Price = 899.50m, Quantity = 40, Category = "Electrónica", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "Teclado Mecánico Logitech", Description = "Teclado mecánico RGB switches brown", Price = 349.90m, Quantity = 60, Category = "Periféricos", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "Mouse Inalámbrico", Description = "Mouse ergonómico inalámbrico 2.4GHz", Price = 89.90m, Quantity = 100, Category = "Periféricos", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "Silla Ergonómica", Description = "Silla de oficina con soporte lumbar ajustable", Price = 1299.00m, Quantity = 15, Category = "Mobiliario", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "Escritorio Ajustable", Description = "Escritorio de pie/sentado motorizado 160x80cm", Price = 2199.00m, Quantity = 8, Category = "Mobiliario", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "Cable HDMI 2m", Description = "Cable HDMI 2.1 de alta velocidad", Price = 29.90m, Quantity = 200, Category = "Accesorios", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "Disco Duro Externo 1TB", Description = "Disco duro portátil USB 3.0 1TB", Price = 219.90m, Quantity = 35, Category = "Almacenamiento", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "Webcam HD 1080p", Description = "Cámara web Full HD con micrófono integrado", Price = 189.90m, Quantity = 3, Category = "Periféricos", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "Audífonos Bluetooth", Description = "Audífonos over-ear con cancelación de ruido", Price = 449.90m, Quantity = 0, Category = "Audio", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "Impresora Multifuncional Epson", Description = "Impresora de tinta continua con escáner y Wi-Fi", Price = 899.00m, Quantity = 12, Category = "Electrónica", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "Tablet Samsung Galaxy Tab", Description = "Tablet 11 pulgadas, 128GB", Price = 1399.00m, Quantity = 18, Category = "Electrónica", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "Parlante Portátil JBL", Description = "Parlante Bluetooth resistente al agua", Price = 329.90m, Quantity = 4, Category = "Audio", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "Micrófono USB", Description = "Micrófono de condensador para videollamadas y streaming", Price = 259.90m, Quantity = 22, Category = "Audio", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "Memoria USB 64GB", Description = "Memoria flash USB 3.2", Price = 39.90m, Quantity = 150, Category = "Almacenamiento", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "SSD Kingston 1TB", Description = "Unidad de estado sólido NVMe M.2", Price = 349.00m, Quantity = 0, Category = "Almacenamiento", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "Hub USB-C 7 en 1", Description = "Adaptador con HDMI, USB 3.0 y lector de tarjetas", Price = 129.90m, Quantity = 45, Category = "Accesorios", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "Mochila para Laptop", Description = "Mochila acolchada para laptops de hasta 15.6 pulgadas", Price = 159.90m, Quantity = 30, Category = "Accesorios", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "Lámpara de Escritorio LED", Description = "Lámpara con brillo regulable y carga inalámbrica", Price = 119.90m, Quantity = 6, Category = "Mobiliario", CreatedAt = DateTime.UtcNow },
                    new Product { Name = "Archivador Metálico", Description = "Archivador de 4 gavetas con cerradura", Price = 699.00m, Quantity = 9, Category = "Mobiliario", CreatedAt = DateTime.UtcNow },
                };

                context.Products.AddRange(products);
                await context.SaveChangesAsync();
                logger.LogInformation("[OK] {Count} productos creados", products.Count);

                SeedInventoryHistory(context, products);
                await context.SaveChangesAsync();
                logger.LogInformation("[OK] Niveles de reorden e historial de movimientos de ejemplo creados");
            }

            logger.LogInformation("[OK] Sistema completado con usuarios y productos");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "[ERROR] Seeding fallido: {Message}", ex.Message);
            throw;
        }
    }

    private static string ResolvePassword(string? configured, string username, string settingName, ILogger logger)
    {
        if (!string.IsNullOrWhiteSpace(configured))
            return configured;

        // Cumple la política de contraseñas: mayúscula, minúscula, número y carácter especial
        var generated = "Aa1!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
        logger.LogWarning(
            "[SEEDING] {Setting} no está definido. Contraseña generada para '{User}': {Password}",
            settingName, username, generated);
        return generated;
    }

    // Crea niveles de reorden y un historial coherente con el stock final de cada producto:
    // una compra inicial, ventas y, en algunos casos, un ajuste por conteo físico.
    private static void SeedInventoryHistory(ApplicationDbContext context, List<Product> products)
    {
        var start = DateTime.UtcNow.AddDays(-30);
        for (var i = 0; i < products.Count; i++)
        {
            var product = products[i];
            var reorderLevel = product.Quantity >= 100 ? 30 : 10;
            var sold = 5 + (i * 3) % 12;
            var adjustment = i % 4 == 0 ? -2 : 0;
            var purchased = product.Quantity + sold - adjustment;

            context.Inventories.Add(new Inventory
            {
                ProductId = product.Id,
                ReorderLevel = reorderLevel,
                ReorderQuantity = reorderLevel * 2,
                LastMovementAt = start.AddDays(20 + i % 8),
                LastCountedAt = adjustment != 0 ? start.AddDays(20 + i % 8) : null
            });

            var balance = 0;
            void AddMovement(MovementType type, int quantity, int newBalance, int day, string notes, string? reason = null)
            {
                context.StockMovements.Add(new StockMovement
                {
                    ProductId = product.Id,
                    Type = type,
                    Quantity = quantity,
                    BalanceBefore = balance,
                    BalanceAfter = newBalance,
                    Notes = notes,
                    AdjustmentReason = reason,
                    CreatedAt = start.AddDays(day).AddHours(9 + i % 8),
                    CreatedBy = "sistema"
                });
                balance = newBalance;
            }

            AddMovement(MovementType.Purchase, purchased, purchased, i % 5, "Compra inicial a proveedor");
            AddMovement(MovementType.Sale, sold, purchased - sold, 10 + i % 10, "Venta a cliente");
            if (adjustment != 0)
            {
                AddMovement(MovementType.Adjustment, Math.Abs(adjustment), product.Quantity, 20 + i % 8,
                    "Diferencia encontrada en el conteo", "Conteo físico mensual");
            }
        }
    }
}
