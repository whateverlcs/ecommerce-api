using EcommerceAPI.Interfaces;
using EcommerceAPI.Models;

namespace EcommerceAPI.Services
{
    public class CartService : ICartService
    {
        private readonly IRedisCacheService _cacheService;
        private readonly IProductService _productService;
        private readonly ILogger<CartService> _logger;

        public CartService(
            IRedisCacheService cacheService,
            IProductService productService,
            ILogger<CartService> logger)
        {
            _cacheService = cacheService;
            _productService = productService;
            _logger = logger;
        }

        public async Task<ShoppingCart> GetCartAsync(string userId)
        {
            return await _cacheService.GetCartAsync(userId);
        }

        public async Task<ShoppingCart> AddToCartAsync(string userId, string productId, int quantity)
        {
            var product = await _productService.GetProductAsync(productId);
            if (product == null)
                throw new ArgumentException("Produto não encontrado");

            if (product.Stock < quantity)
                throw new InvalidOperationException("Estoque insuficiente");

            var cart = await _cacheService.GetCartAsync(userId);

            var existingItem = cart.Items.FirstOrDefault(x => x.ProductId == productId);
            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                cart.Items.Add(new CartItem
                {
                    ProductId = product.Id!,
                    ProductName = product.Name,
                    Price = product.Price,
                    Quantity = quantity
                });
            }

            cart.LastUpdated = DateTime.UtcNow;
            await _cacheService.UpdateCartAsync(userId, cart);

            _logger.LogInformation("Item adicionado ao carrinho: User={UserId}, Product={ProductId}", userId, productId);

            return cart;
        }

        public async Task<ShoppingCart> UpdateCartItemAsync(string userId, string productId, int quantity)
        {
            var cart = await _cacheService.GetCartAsync(userId);

            var item = cart.Items.FirstOrDefault(x => x.ProductId == productId);
            if (item == null)
                throw new ArgumentException("Item não encontrado no carrinho");

            if (quantity <= 0)
            {
                cart.Items.Remove(item);
            }
            else
            {
                var product = await _productService.GetProductAsync(productId);
                if (product == null)
                    throw new ArgumentException("Produto não encontrado");

                if (product.Stock < quantity)
                    throw new InvalidOperationException("Estoque insuficiente");

                item.Quantity = quantity;
            }

            cart.LastUpdated = DateTime.UtcNow;
            await _cacheService.UpdateCartAsync(userId, cart);

            return cart;
        }

        public async Task<ShoppingCart> RemoveFromCartAsync(string userId, string productId)
        {
            var cart = await _cacheService.GetCartAsync(userId);

            var item = cart.Items.FirstOrDefault(x => x.ProductId == productId);
            if (item != null)
            {
                cart.Items.Remove(item);
                cart.LastUpdated = DateTime.UtcNow;
                await _cacheService.UpdateCartAsync(userId, cart);
            }

            return cart;
        }

        public async Task ClearCartAsync(string userId)
        {
            await _cacheService.ClearCartAsync(userId);
        }

        public async Task<bool> ValidateCartForCheckoutAsync(string userId)
        {
            var cart = await _cacheService.GetCartAsync(userId);
            return cart.Items.Any();
        }
    }
}