using EcommerceAPI.Models;

namespace EcommerceAPI.DTOs
{
    public class CreateOrderRequest
    {
        public Address ShippingAddress { get; set; } = null!;
    }
}