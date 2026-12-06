using InventoryManagementAPI.Application.DTOs.Product;

namespace InventoryManagementAPI.Application.Interfaces;

public interface IProductService
{
    Task<List<ProductResponse>> GetAllProductsAsync();

    /// <summary>
    /// Busca productos activos por nombre y categoría, paginando en la base de datos
    /// </summary>
    Task<PagedProductsResponse> SearchProductsAsync(string? search, string? category, int page, int pageSize);
    Task<ProductResponse?> GetProductByIdAsync(int id);
    Task<ProductResponse> CreateProductAsync(CreateProductRequest request);
    Task<ProductResponse?> UpdateProductAsync(int id, UpdateProductRequest request);
    Task<bool> DeleteProductAsync(int id);
}
