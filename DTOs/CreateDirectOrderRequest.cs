using EcommerceAPI.Models;

namespace EcommerceAPI.DTOs
{
    public class CreateDirectOrderRequest
    {
        public List<DirectOrderItem> Items { get; set; } = new();
        public Address ShippingAddress { get; set; } = null!;
    }
}