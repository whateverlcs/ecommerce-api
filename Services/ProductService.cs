using EcommerceAPI.Interfaces;
using EcommerceAPI.Models;
using EcommerceAPI.Settings;
using Microsoft.Extensions.Options;

namespace EcommerceAPI.Services
{
    public class ProductService : IProductService
    {
        private readonly MongoDBService _mongoDBService;
        private readonly IRedisCacheService _cacheService;
        private readonly ILogger<ProductService> _logger;
        private readonly CacheDurationSettings _cacheDurations;

        public ProductService(
            MongoDBService mongoDBService,
            IRedisCacheService cacheService,
            IOptions<CacheDurationSettings> cacheDurations,
            ILogger<ProductService> logger)
        {
            _mongoDBService = mongoDBService;
            _cacheService = cacheService;
            _cacheDurations = cacheDurations.Value;
            _logger = logger;
        }

        public async Task<Product> CreateProductAsync(Product product)
        {
            var createdProduct = await _mongoDBService.CreateProductAsync(product);

            await _cacheService.RemoveAsync($"products:category:{product.Category}");
            await _cacheService.RemoveAsync("products:all");

            _logger.LogInformation("Produto criado: {ProductId}", createdProduct.Id);
            return createdProduct;
        }

        public async Task<List<Product>> GetProductsAsync(string? category = null)
        {
            var cacheKey = category == null ? "products:all" : $"products:category:{category}";

            var cachedProducts = await _cacheService.GetCachedProductsAsync(cacheKey);
            if (cachedProducts != null)
            {
                _logger.LogInformation("✅ Cache HIT para produtos categoria: {Category}", category ?? "all");
                return cachedProducts;
            }

            _logger.LogInformation("❌ Cache MISS para produtos categoria: {Category}", category ?? "all");

            List<Product> products;
            if (string.IsNullOrEmpty(category))
            {
                products = await _mongoDBService.GetProductsAsync();
            }
            else
            {
                products = await _mongoDBService.GetProductsByCategoryAsync(category);
            }

            if (products.Any())
            {
                await _cacheService.CacheProductsAsync(cacheKey, products);
            }

            return products;
        }

        public async Task<Product?> GetProductAsync(string id)
        {
            var cachedProduct = await _cacheService.GetCachedProductAsync(id);
            if (cachedProduct != null)
            {
                _logger.LogDebug("Cache HIT para produto individual: {ProductId}", id);
                return cachedProduct;
            }

            _logger.LogDebug("Cache MISS para produto individual: {ProductId}", id);

            var product = await _mongoDBService.GetProductByIdAsync(id);

            if (product != null)
            {
                await _cacheService.CacheProductAsync(product);
            }

            return product;
        }

        public async Task UpdateProductAsync(string id, Product product)
        {
            var existingProduct = await GetProductAsync(id);
            if (existingProduct == null)
                throw new ArgumentException("Produto não encontrado");

            product.Id = existingProduct.Id;
            await _mongoDBService.UpdateProductAsync(id, product);

            await _cacheService.RemoveAsync($"product:{id}");
            await _cacheService.RemoveAsync($"products:category:{existingProduct.Category}");
            await _cacheService.RemoveAsync($"products:category:{product.Category}");
            await _cacheService.RemoveAsync("products:all");

            _logger.LogInformation("Produto atualizado: {ProductId}", id);
        }

        public async Task DeleteProductAsync(string id)
        {
            var product = await GetProductAsync(id);
            if (product == null) return;

            await _mongoDBService.DeleteProductAsync(id);

            await _cacheService.RemoveAsync($"product:{id}");
            await _cacheService.RemoveAsync($"products:category:{product.Category}");
            await _cacheService.RemoveAsync("products:all");

            _logger.LogInformation("Produto deletado: {ProductId}", id);
        }

        public async Task<List<Product>> SearchProductsAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return await GetProductsAsync();

            var cachedResults = await _cacheService.GetCachedSearchResultsAsync(searchTerm);
            if (cachedResults != null)
            {
                _logger.LogInformation("✅ Cache HIT para busca: {SearchTerm}", searchTerm);
                return cachedResults;
            }

            _logger.LogInformation("❌ Cache MISS para busca: {SearchTerm}", searchTerm);

            var products = await _mongoDBService.SearchProductsAsync(searchTerm);

            if (products.Any())
            {
                await _cacheService.CacheSearchResultsAsync(searchTerm, products);
            }

            return products;
        }

        public async Task<List<CategoryStats>> GetCategoryStatsAsync()
        {
            var cacheKey = "category:stats";

            var cachedStats = await _cacheService.GetAsync<List<CategoryStats>>(cacheKey);
            if (cachedStats != null)
                return cachedStats;

            var stats = await _mongoDBService.GetCategoryStatsAsync();

            var expiry = TimeSpan.FromMinutes(_cacheDurations.Categories);
            await _cacheService.SetAsync(cacheKey, stats, expiry);

            return stats;
        }
    }
}