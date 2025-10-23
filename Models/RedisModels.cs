namespace EcommerceAPI.Models
{
    public class ShoppingCart
    {
        public string UserId { get; set; } = null!;
        public List<CartItem> Items { get; set; } = new();
        public decimal Total => Items.Sum(x => x.Subtotal);
        public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
    }

    public class CartItem
    {
        public string ProductId { get; set; } = null!;
        public string ProductName { get; set; } = null!;
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public decimal Subtotal => Price * Quantity;
    }

    public class UserSession
    {
        public string UserId { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string Name { get; set; } = null!;
        public List<string> Roles { get; set; } = new();
        public DateTime LoginTime { get; set; }
        public DateTime LastActivity { get; set; }
    }

    public class CartItemRequest
    {
        public string ProductId { get; set; } = null!;
        public int Quantity { get; set; } = 1;
    }
}