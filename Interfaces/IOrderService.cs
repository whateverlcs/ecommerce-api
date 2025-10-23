using EcommerceAPI.DTOs;
using EcommerceAPI.Models;

namespace EcommerceAPI.Interfaces
{
    public interface IOrderService
    {
        Task<Order> CreateOrderFromCartAsync(string userId, Address shippingAddress);

        Task<Order> CreateDirectOrderAsync(string userId, List<DirectOrderItem> items, Address shippingAddress);

        Task<Order?> GetOrderAsync(string orderId);

        Task<List<Order>> GetUserOrdersAsync(string userId);

        Task UpdateOrderStatusAsync(string orderId, string status);

        Task<bool> CanUserAccessOrderAsync(string userId, string orderId);

        Task<bool> IsOrderRateLimitedAsync(string userId);
    }
}