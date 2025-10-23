using EcommerceAPI.Models;

namespace EcommerceAPI.Interfaces
{
    public interface IProductService
    {
        Task<Product> CreateProductAsync(Product product);

        Task<List<Product>> GetProductsAsync(string? category = null);

        Task<Product?> GetProductAsync(string id);

        Task UpdateProductAsync(string id, Product product);

        Task DeleteProductAsync(string id);

        Task<List<Product>> SearchProductsAsync(string searchTerm);

        Task<List<CategoryStats>> GetCategoryStatsAsync();
    }
}