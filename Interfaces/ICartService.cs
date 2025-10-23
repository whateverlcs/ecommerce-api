using EcommerceAPI.Models;

namespace EcommerceAPI.Interfaces
{
    public interface ICartService
    {
        Task<ShoppingCart> GetCartAsync(string userId);

        Task<ShoppingCart> AddToCartAsync(string userId, string productId, int quantity);

        Task<ShoppingCart> UpdateCartItemAsync(string userId, string productId, int quantity);

        Task<ShoppingCart> RemoveFromCartAsync(string userId, string productId);

        Task ClearCartAsync(string userId);

        Task<bool> ValidateCartForCheckoutAsync(string userId);
    }
}