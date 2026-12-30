using System.ComponentModel.DataAnnotations;

namespace RoboNET.Models
{
    public class AdminLoginViewModel
    {
        [Required(ErrorMessage = "Enter your username or email.")]
        [Display(Name = "Username or email")]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your password.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }

        public string? ReturnUrl { get; set; }
    }

    public class ProductStats
    {
        public int TotalProducts { get; set; }
        public int FeaturedCount { get; set; }
        public int OutOfStockCount { get; set; }
        public int LowStockCount { get; set; }
        public int TotalStock { get; set; }
    }

    public class AdminDashboardViewModel
    {
        public ProductStats Stats { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
        public Dictionary<int, int> CategoryCounts { get; set; } = new();
        public List<Product> LowStockProducts { get; set; } = new();
    }

    public class AdminProductListViewModel
    {
        public List<Product> Products { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
        public string Query { get; set; } = string.Empty;
        public int? CategoryId { get; set; }
    }

    public class ProductFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Product name is required.")]
        [StringLength(150, ErrorMessage = "Product name must be 150 characters or fewer.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "SKU is required.")]
        [StringLength(40, ErrorMessage = "SKU must be 40 characters or fewer.")]
        public string Sku { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Choose a category.")]
        public int CategoryId { get; set; }

        [Range(typeof(decimal), "0", "99999999.99", ErrorMessage = "Enter a price between 0 and 99,999,999.99.")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Description is required.")]
        [StringLength(4000, ErrorMessage = "Description must be 4000 characters or fewer.")]
        public string Description { get; set; } = string.Empty;

        [Range(0, 1000000, ErrorMessage = "Stock must be between 0 and 1,000,000.")]
        public int Stock { get; set; }

        public bool Featured { get; set; }

        public List<Category> Categories { get; set; } = new();
    }

    public class AdminCategoryListViewModel
    {
        public List<Category> Categories { get; set; } = new();
        public Dictionary<int, int> ProductCounts { get; set; } = new();
    }

    public class CategoryFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Category name is required.")]
        [StringLength(100, ErrorMessage = "Category name must be 100 characters or fewer.")]
        public string Name { get; set; } = string.Empty;

        public int ProductCount { get; set; }
    }
}
