namespace EcommerceAPI.DTOs
{
    public class DirectOrderItem
    {
        public string ProductId { get; set; } = null!;
        public string ProductName { get; set; } = null!;
        public decimal Price { get; set; }
        public int Quantity { get; set; } = 1;
    }
}