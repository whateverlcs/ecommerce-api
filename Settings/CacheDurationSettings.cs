namespace EcommerceAPI.Settings
{
    public class CacheDurationSettings
    {
        //Minutos
        public int Products { get; set; } = 30;

        public int Categories { get; set; } = 60;
        public int UserSessions { get; set; } = 1440;
        public int ShoppingCart { get; set; } = 10080;
        public int SearchResults { get; set; } = 10;
    }
}