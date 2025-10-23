using EcommerceAPI.Models;

namespace EcommerceAPI.Services
{
    public interface IRedisCacheService
    {
        // Operações básicas de cache
        Task<T?> GetAsync<T>(string key);

        Task SetAsync<T>(string key, T value, TimeSpan? expiry = null);

        Task<bool> RemoveAsync(string key);

        Task<bool> ExistsAsync(string key);

        // Operações específicas para e-commerce
        Task<ShoppingCart> GetCartAsync(string userId);

        Task UpdateCartAsync(string userId, ShoppingCart cart);

        Task<bool> ClearCartAsync(string userId);

        // Gerenciamento de sessão
        Task<UserSession> GetSessionAsync(string sessionId);

        Task UpdateSessionAsync(string sessionId, UserSession session);

        Task<bool> RemoveSessionAsync(string sessionId);

        // Cache de catálogo
        Task CacheProductsAsync(string category, List<Product> products);

        Task<List<Product>?> GetCachedProductsAsync(string category);

        // Cache de produtos individuais
        Task CacheProductAsync(Product product);

        Task<Product?> GetCachedProductAsync(string productId);

        // Cache de busca
        Task CacheSearchResultsAsync(string searchTerm, List<Product> products);

        Task<List<Product>?> GetCachedSearchResultsAsync(string searchTerm);

        // Rate limiting
        Task<bool> IsRateLimited(string key, int maxRequests, TimeSpan window);
    }
}