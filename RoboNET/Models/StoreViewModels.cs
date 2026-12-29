namespace RoboNET.Models
{
    public class CategorySidebarViewModel
    {
        public List<Category> Categories { get; set; } = new();
        public int? ActiveId { get; set; }
    }

    public class HomeViewModel
    {
        public List<Category> Categories { get; set; } = new();
        public Dictionary<int, int> CategoryCounts { get; set; } = new();
        public List<Product> FeaturedProducts { get; set; } = new();
    }

    public class CategoryIndexViewModel
    {
        public List<Category> Categories { get; set; } = new();
        public Dictionary<int, int> CategoryCounts { get; set; } = new();
    }

    public class CategoryDetailsViewModel
    {
        public List<Category> Categories { get; set; } = new();
        public Category Category { get; set; } = null!;
        public List<Product> Products { get; set; } = new();
    }

    public class SearchViewModel
    {
        public List<Category> Categories { get; set; } = new();
        public string Query { get; set; } = string.Empty;
        public List<Product> Products { get; set; } = new();
    }

    public class HeroSlide
    {
        public string Url { get; set; } = string.Empty;
        public bool IsVideo { get; set; }
    }

    public class ProductDetailsViewModel
    {
        public List<Category> Categories { get; set; } = new();
        public Product Product { get; set; } = null!;
        public List<Product> RelatedProducts { get; set; } = new();
    }

    public class CartItem
    {
        public Product Product { get; set; } = null!;
        public int Quantity { get; set; }
        public decimal LineTotal => Product.Price * Quantity;
    }

    public class CartViewModel
    {
        public List<CartItem> Items { get; set; } = new();
        public decimal Total => Items.Sum(item => item.LineTotal);
    }
}
