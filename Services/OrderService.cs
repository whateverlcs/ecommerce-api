using EcommerceAPI.DTOs;
using EcommerceAPI.Interfaces;
using EcommerceAPI.Models;

namespace EcommerceAPI.Services
{
    public class OrderService : IOrderService
    {
        private readonly MongoDBService _mongoDBService;
        private readonly IRedisCacheService _cacheService;
        private readonly ICartService _cartService;
        private readonly IProductService _productService;
        private readonly ILogger<OrderService> _logger;

        public OrderService(
            MongoDBService mongoDBService,
            IRedisCacheService cacheService,
            ICartService cartService,
            IProductService productService,
            ILogger<OrderService> logger)
        {
            _mongoDBService = mongoDBService;
            _cacheService = cacheService;
            _cartService = cartService;
            _productService = productService;
            _logger = logger;
        }

        public async Task<bool> IsOrderRateLimitedAsync(string userId)
        {
            var rateLimitKey = $"rate_limit:create_order:{userId}";
            return await _cacheService.IsRateLimited(rateLimitKey, 5, TimeSpan.FromMinutes(10));
        }

        public async Task<Order> CreateOrderFromCartAsync(string userId, Address shippingAddress)
        {
            if (await IsOrderRateLimitedAsync(userId))
            {
                throw new InvalidOperationException("Muitas tentativas de pedido. Tente novamente em alguns minutos.");
            }

            var cart = await _cartService.GetCartAsync(userId);
            if (!cart.Items.Any())
            {
                throw new ArgumentException("Carrinho vazio");
            }

            await ValidateCartForOrderAsync(cart);

            return await CreateOrderInternalAsync(userId, cart, shippingAddress);
        }

        public async Task<Order> CreateDirectOrderAsync(string userId, List<DirectOrderItem> items, Address shippingAddress)
        {
            var cart = new ShoppingCart
            {
                UserId = userId,
                Items = items.Select(item => new CartItem
                {
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Price = item.Price,
                    Quantity = item.Quantity
                }).ToList(),
                LastUpdated = DateTime.UtcNow
            };

            await ValidateCartForOrderAsync(cart);

            return await CreateOrderInternalAsync(userId, cart, shippingAddress);
        }

        private async Task ValidateCartForOrderAsync(ShoppingCart cart)
        {
            foreach (var cartItem in cart.Items)
            {
                var product = await _productService.GetProductAsync(cartItem.ProductId);
                if (product == null)
                    throw new ArgumentException($"Produto {cartItem.ProductId} não encontrado");

                if (product.Stock < cartItem.Quantity)
                    throw new InvalidOperationException($"Estoque insuficiente para {product.Name}");
            }
        }

        private async Task<Order> CreateOrderInternalAsync(string userId, ShoppingCart cart, Address shippingAddress)
        {
            var productIds = cart.Items.Select(i => i.ProductId).ToList();
            var products = await _mongoDBService.GetProductsByIdsAsync(productIds);

            var order = new Order
            {
                UserId = userId,
                Items = cart.Items.Select(item => new OrderItem
                {
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Price = item.Price,
                    Quantity = item.Quantity
                }).ToList(),
                TotalAmount = cart.Total,
                ShippingAddress = shippingAddress,
                Status = "confirmed",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var createdOrder = await _mongoDBService.CreateOrderAsync(order);

            foreach (var item in cart.Items)
            {
                var product = products.First(p => p.Id == item.ProductId);
                var newStock = product.Stock - item.Quantity;
                await _mongoDBService.UpdateProductStockAsync(item.ProductId, newStock);

                await _cacheService.RemoveAsync($"product:{item.ProductId}");
            }

            if (await _cartService.ValidateCartForCheckoutAsync(userId))
            {
                await _cartService.ClearCartAsync(userId);
            }

            await _cacheService.RemoveAsync($"user_orders:{userId}");

            _logger.LogInformation("Pedido criado: {OrderId} para usuário {UserId}", createdOrder.Id, userId);

            return createdOrder;
        }

        public async Task<Order?> GetOrderAsync(string orderId)
        {
            return await _mongoDBService.GetOrderByIdAsync(orderId);
        }

        public async Task<List<Order>> GetUserOrdersAsync(string userId)
        {
            var cacheKey = $"user_orders:{userId}";

            var cachedOrders = await _cacheService.GetAsync<List<Order>>(cacheKey);
            if (cachedOrders != null)
            {
                return cachedOrders;
            }

            var orders = await _mongoDBService.GetOrdersByUserAsync(userId);

            if (orders.Any())
            {
                await _cacheService.SetAsync(cacheKey, orders, TimeSpan.FromMinutes(10));
            }

            return orders;
        }

        public async Task UpdateOrderStatusAsync(string orderId, string status)
        {
            await _mongoDBService.UpdateOrderStatusAsync(orderId, status);

            var order = await _mongoDBService.GetOrderByIdAsync(orderId);
            if (order != null)
            {
                await _cacheService.RemoveAsync($"user_orders:{order.UserId}");
            }

            _logger.LogInformation("Status do pedido {OrderId} atualizado para: {Status}", orderId, status);
        }

        public async Task<bool> CanUserAccessOrderAsync(string userId, string orderId)
        {
            var order = await _mongoDBService.GetOrderByIdAsync(orderId);
            return order != null && order.UserId == userId;
        }
    }
}