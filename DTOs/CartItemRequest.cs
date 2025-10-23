namespace EcommerceAPI.DTOs
{
    public class CartItemRequest
    {
        public string ProductId { get; set; } = null!;
        public int Quantity { get; set; } = 1;
    }
}