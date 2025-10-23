using EcommerceAPI.Models;
using EcommerceAPI.Settings;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using System.Text.Json;

namespace EcommerceAPI.Services
{
    public class RedisCacheService : IRedisCacheService
    {
        private readonly IDatabase _database;
        private readonly ILogger<RedisCacheService> _logger;
        private readonly CacheDurationSettings _cacheDurations;

        public RedisCacheService(
            IConnectionMultiplexer redis,
            IOptions<CacheDurationSettings> cacheDurations,
            ILogger<RedisCacheService> logger)
        {
            _database = redis.GetDatabase();
            _cacheDurations = cacheDurations.Value;
            _logger = logger;
        }

        public async Task<T?> GetAsync<T>(string key)
        {
            try
            {
                var cachedValue = await _database.StringGetAsync(key);
                if (cachedValue.IsNullOrEmpty)
                {
                    _logger.LogDebug("Cache MISS para key: {Key}", key);
                    return default;
                }

                _logger.LogDebug("Cache HIT para key: {Key}", key);
                return JsonSerializer.Deserialize<T>(cachedValue!);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao buscar do cache key: {Key}", key);
                return default;
            }
        }

        public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
        {
            try
            {
                var serializedValue = JsonSerializer.Serialize(value);
                await _database.StringSetAsync(key, serializedValue, expiry);
                _logger.LogDebug("Cache SET para key: {Key} com expiry: {Expiry}", key, expiry);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao salvar no cache key: {Key}", key);
            }
        }

        public async Task<bool> RemoveAsync(string key)
        {
            return await _database.KeyDeleteAsync(key);
        }

        public async Task<bool> ExistsAsync(string key)
        {
            return await _database.KeyExistsAsync(key);
        }

        public async Task<ShoppingCart> GetCartAsync(string userId)
        {
            var cartKey = $"cart:{userId}";
            var cart = await GetAsync<ShoppingCart>(cartKey);
            return cart ?? new ShoppingCart { UserId = userId };
        }

        public async Task UpdateCartAsync(string userId, ShoppingCart cart)
        {
            var cartKey = $"cart:{userId}";
            var expiry = TimeSpan.FromMinutes(_cacheDurations.ShoppingCart);
            await SetAsync(cartKey, cart, expiry);
        }

        public async Task<bool> ClearCartAsync(string userId)
        {
            var cartKey = $"cart:{userId}";
            return await RemoveAsync(cartKey);
        }

        public async Task<UserSession> GetSessionAsync(string sessionId)
        {
            var sessionKey = $"session:{sessionId}";
            return await GetAsync<UserSession>(sessionKey);
        }

        public async Task UpdateSessionAsync(string sessionId, UserSession session)
        {
            var sessionKey = $"session:{sessionId}";
            var expiry = TimeSpan.FromMinutes(_cacheDurations.UserSessions);
            await SetAsync(sessionKey, session, expiry);
        }

        public async Task<bool> RemoveSessionAsync(string sessionId)
        {
            var sessionKey = $"session:{sessionId}";
            return await RemoveAsync(sessionKey);
        }

        public async Task CacheProductsAsync(string category, List<Product> products)
        {
            var categoryKey = $"products:category:{category}";
            var expiry = TimeSpan.FromMinutes(_cacheDurations.Categories);
            await SetAsync(categoryKey, products, expiry);
        }

        public async Task<List<Product>?> GetCachedProductsAsync(string category)
        {
            var categoryKey = $"products:category:{category}";
            return await GetAsync<List<Product>>(categoryKey);
        }

        public async Task CacheProductAsync(Product product)
        {
            var productKey = $"product:{product.Id}";
            var expiry = TimeSpan.FromMinutes(_cacheDurations.Products);
            await SetAsync(productKey, product, expiry);
        }

        public async Task<Product?> GetCachedProductAsync(string productId)
        {
            var productKey = $"product:{productId}";
            return await GetAsync<Product>(productKey);
        }

        public async Task CacheSearchResultsAsync(string searchTerm, List<Product> products)
        {
            var searchKey = $"search:{searchTerm.ToLower()}";
            var expiry = TimeSpan.FromMinutes(_cacheDurations.SearchResults);
            await SetAsync(searchKey, products, expiry);
        }

        public async Task<List<Product>?> GetCachedSearchResultsAsync(string searchTerm)
        {
            var searchKey = $"search:{searchTerm.ToLower()}";
            return await GetAsync<List<Product>>(searchKey);
        }

        public async Task<bool> IsRateLimited(string key, int maxRequests, TimeSpan window)
        {
            var current = await _database.StringIncrementAsync(key);
            if (current == 1)
            {
                await _database.KeyExpireAsync(key, window);
            }

            return current > maxRequests;
        }
    }
}