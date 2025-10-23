using EcommerceAPI.Models;
using EcommerceAPI.Settings;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace EcommerceAPI.Services
{
    public class MongoDBService
    {
        private readonly IMongoCollection<Product> _productsCollection;

        private readonly IMongoCollection<Order> _ordersCollection;

        public MongoDBService(IOptions<MongoDBSettings> mongoDBSettings)
        {
            var client = new MongoClient(mongoDBSettings.Value.ConnectionString);

            var database = client.GetDatabase(mongoDBSettings.Value.DatabaseName);

            _productsCollection = database.GetCollection<Product>("Products");
            _ordersCollection = database.GetCollection<Order>("Orders");
        }

        public async Task<Product> CreateProductAsync(Product product)
        {
            await _productsCollection.InsertOneAsync(product);
            return product;
        }

        public async Task<List<Product>> GetProductsAsync()
        {
            return await _productsCollection
                .Find(p => p.IsActive)
                .SortByDescending(p => p.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<Product>> GetProductsByCategoryAsync(string category)
        {
            return await _productsCollection
                .Find(p => p.IsActive && p.Category == category)
                .ToListAsync();
        }

        public async Task<Product?> GetProductByIdAsync(string id)
        {
            return await _productsCollection
                .Find(p => p.Id == id && p.IsActive)
                .FirstOrDefaultAsync();
        }

        public async Task<List<Product>> GetProductsByIdsAsync(List<string> ids)
        {
            return await _productsCollection
                .Find(p => ids.Contains(p.Id!) && p.IsActive)
                .ToListAsync();
        }

        public async Task UpdateProductAsync(string id, Product product)
        {
            await _productsCollection.ReplaceOneAsync(p => p.Id == id, product);
        }

        public async Task UpdateProductStockAsync(string productId, int newStock)
        {
            var filter = Builders<Product>.Filter.Eq(p => p.Id, productId);
            var update = Builders<Product>.Update.Set(p => p.Stock, newStock);
            await _productsCollection.UpdateOneAsync(filter, update);
        }

        public async Task DeleteProductAsync(string id)
        {
            var filter = Builders<Product>.Filter.Eq(p => p.Id, id);
            var update = Builders<Product>.Update.Set(p => p.IsActive, false);
            await _productsCollection.UpdateOneAsync(filter, update);
        }

        public async Task<Order> CreateOrderAsync(Order order)
        {
            await _ordersCollection.InsertOneAsync(order);
            return order;
        }

        public async Task<Order?> GetOrderByIdAsync(string id)
        {
            return await _ordersCollection
                .Find(o => o.Id == id)
                .FirstOrDefaultAsync();
        }

        public async Task<List<Order>> GetOrdersByUserAsync(string userId)
        {
            return await _ordersCollection
                .Find(o => o.UserId == userId)
                .SortByDescending(o => o.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<Order>> GetAllOrdersAsync()
        {
            return await _ordersCollection
                .Find(_ => true)
                .SortByDescending(o => o.CreatedAt)
                .ToListAsync();
        }

        public async Task UpdateOrderStatusAsync(string orderId, string status)
        {
            var filter = Builders<Order>.Filter.Eq(o => o.Id, orderId);
            var update = Builders<Order>.Update
                .Set(o => o.Status, status)
                .Set(o => o.UpdatedAt, DateTime.UtcNow);
            await _ordersCollection.UpdateOneAsync(filter, update);
        }

        public async Task<List<Product>> SearchProductsAsync(string searchTerm)
        {
            var filter = Builders<Product>.Filter.And(
                Builders<Product>.Filter.Eq(p => p.IsActive, true),
                Builders<Product>.Filter.Or(
                    Builders<Product>.Filter.Regex(p => p.Name, new MongoDB.Bson.BsonRegularExpression(searchTerm, "i")),
                    Builders<Product>.Filter.Regex(p => p.Description, new MongoDB.Bson.BsonRegularExpression(searchTerm, "i")),
                    Builders<Product>.Filter.AnyIn(p => p.Tags, new[] { searchTerm.ToLower() })
                )
            );

            return await _productsCollection
                .Find(filter)
                .SortByDescending(p => p.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<CategoryStats>> GetCategoryStatsAsync()
        {
            var stats = await _productsCollection
                .Aggregate()
                .Match(p => p.IsActive)
                .Group(
                    p => p.Category,
                    g => new CategoryStats
                    {
                        Category = g.Key,
                        ProductCount = g.Count(),
                        TotalStock = g.Sum(p => p.Stock),
                        AveragePrice = g.Average(p => p.Price)
                    }
                )
                .ToListAsync();

            return stats;
        }
    }
}