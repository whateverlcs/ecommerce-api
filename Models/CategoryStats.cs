namespace EcommerceAPI.Models
{
    public class CategoryStats
    {
        public string Category { get; set; } = null!;
        public int ProductCount { get; set; }
        public int TotalStock { get; set; }
        public decimal AveragePrice { get; set; }
    }
}