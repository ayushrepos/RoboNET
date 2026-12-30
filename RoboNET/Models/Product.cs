using System.Globalization;

namespace RoboNET.Models
{
    public class Product
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string Description { get; set; } = string.Empty;
        public int Stock { get; set; }
        public bool Featured { get; set; }

        public string PriceText => "$" + Price.ToString("0.00", CultureInfo.InvariantCulture);
    }
}
