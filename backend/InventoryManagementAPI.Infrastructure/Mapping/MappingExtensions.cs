using InventoryManagementAPI.Application.DTOs.Auth;
using InventoryManagementAPI.Application.DTOs.Product;
using InventoryManagementAPI.Domain.Entities;

namespace InventoryManagementAPI.Infrastructure.Mapping;

/// <summary>
/// Mapeo explícito entre entidades y DTOs (reemplaza a AutoMapper).
/// </summary>
public static class MappingExtensions
{
    public static UserResponse ToResponse(this User user) => new()
    {
        Id = user.Id,
        Username = user.Username,
        Email = user.Email,
        Role = user.Role.ToString(),
        IsActive = user.IsActive,
        CreatedAt = user.CreatedAt
    };

    public static ProductResponse ToResponse(this Product product) => new()
    {
        Id = product.Id,
        Name = product.Name,
        Description = product.Description,
        Price = product.Price,
        Quantity = product.Quantity,
        Category = product.Category,
        IsActive = product.IsActive,
        CreatedAt = product.CreatedAt,
        UpdatedAt = product.UpdatedAt
    };

    public static List<ProductResponse> ToResponse(this IEnumerable<Product> products) =>
        products.Select(p => p.ToResponse()).ToList();

    public static Product ToEntity(this CreateProductRequest request) => new()
    {
        Name = request.Name,
        Description = request.Description,
        Price = request.Price,
        Quantity = request.Quantity,
        Category = request.Category
    };
}
