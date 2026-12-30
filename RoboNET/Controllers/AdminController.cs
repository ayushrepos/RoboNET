using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using RoboNET.Data;
using RoboNET.Models;

namespace RoboNET.Controllers
{
    [Authorize(Policy = IdentitySeeder.AdminRolePolicy)]
    public class AdminController : Controller
    {
        private readonly StoreRepository _store;

        public AdminController(StoreRepository store)
        {
            _store = store;
        }

        [HttpGet("/Admin")]
        public async Task<IActionResult> Index()
        {
            var model = new AdminDashboardViewModel
            {
                Stats = await _store.GetProductStatsAsync(),
                Categories = await _store.GetCategoriesAsync(),
                CategoryCounts = await _store.GetCategoryCountsAsync(),
                LowStockProducts = await _store.GetLowStockProductsAsync(8)
            };

            return View(model);
        }

        [HttpGet("/Admin/Orders")]
        public async Task<IActionResult> Orders()
        {
            return View(new AdminOrderListViewModel
            {
                Orders = await _store.GetOrdersAsync()
            });
        }

        [HttpGet("/Admin/Products")]
        public async Task<IActionResult> Products(string? q, int? categoryId)
        {
            var query = (q ?? string.Empty).Trim();
            var model = new AdminProductListViewModel
            {
                Products = await _store.GetAdminProductsAsync(query, categoryId),
                Categories = await _store.GetCategoriesAsync(),
                Query = query,
                CategoryId = categoryId
            };

            return View(model);
        }

        [HttpGet("/Admin/Products/New")]
        public async Task<IActionResult> NewProduct()
        {
            return View("ProductForm", new ProductFormViewModel
            {
                Categories = await _store.GetCategoriesAsync()
            });
        }

        [HttpPost("/Admin/Products/New")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NewProduct(ProductFormViewModel model)
        {
            model.Id = 0;
            await ValidateProductAsync(model);
            if (!ModelState.IsValid)
            {
                model.Categories = await _store.GetCategoriesAsync();
                return View("ProductForm", model);
            }

            try
            {
                var id = await _store.CreateProductAsync(ToProduct(model));
                TempData["AdminMessage"] = $"Product \"{model.Name}\" created.";
                return RedirectToAction(nameof(EditProduct), new { id });
            }
            catch (MySqlException ex) when (ex.Number == 1062)
            {
                ModelState.AddModelError(nameof(model.Sku), "That SKU is already used by another product.");
            }

            model.Categories = await _store.GetCategoriesAsync();
            return View("ProductForm", model);
        }

        [HttpGet("/Admin/Products/{id:int}/Edit")]
        public async Task<IActionResult> EditProduct(int id)
        {
            var product = await _store.GetProductAsync(id);
            if (product == null)
            {
                TempData["AdminError"] = "That product could not be found.";
                return RedirectToAction(nameof(Products));
            }

            return View("ProductForm", new ProductFormViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Sku = product.Sku,
                CategoryId = product.CategoryId,
                Price = product.Price,
                Description = product.Description,
                Stock = product.Stock,
                Featured = product.Featured,
                Categories = await _store.GetCategoriesAsync()
            });
        }

        [HttpPost("/Admin/Products/{id:int}/Edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProduct(int id, ProductFormViewModel model)
        {
            var product = await _store.GetProductAsync(id);
            if (product == null)
            {
                TempData["AdminError"] = "That product could not be found.";
                return RedirectToAction(nameof(Products));
            }

            model.Id = id;
            await ValidateProductAsync(model);
            if (!ModelState.IsValid)
            {
                model.Categories = await _store.GetCategoriesAsync();
                return View("ProductForm", model);
            }

            try
            {
                await _store.UpdateProductAsync(ToProduct(model));
                TempData["AdminMessage"] = $"Product \"{model.Name}\" saved.";
                return RedirectToAction(nameof(EditProduct), new { id });
            }
            catch (MySqlException ex) when (ex.Number == 1062)
            {
                ModelState.AddModelError(nameof(model.Sku), "That SKU is already used by another product.");
            }

            model.Categories = await _store.GetCategoriesAsync();
            return View("ProductForm", model);
        }

        [HttpPost("/Admin/Products/{id:int}/Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _store.GetProductAsync(id);
            if (product == null)
            {
                TempData["AdminError"] = "That product could not be found.";
            }
            else
            {
                await _store.DeleteProductAsync(id);
                TempData["AdminMessage"] = $"Deleted product \"{product.Name}\".";
            }

            return RedirectToAction(nameof(Products));
        }

        [HttpGet("/Admin/Categories")]
        public async Task<IActionResult> Categories()
        {
            return View(new AdminCategoryListViewModel
            {
                Categories = await _store.GetCategoriesAsync(),
                ProductCounts = await _store.GetCategoryCountsAsync()
            });
        }

        [HttpGet("/Admin/Categories/New")]
        public IActionResult NewCategory()
        {
            return View("CategoryForm", new CategoryFormViewModel());
        }

        [HttpPost("/Admin/Categories/New")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NewCategory(CategoryFormViewModel model)
        {
            model.Id = 0;
            model.ProductCount = 0;
            await ValidateCategoryAsync(model);
            if (!ModelState.IsValid)
            {
                return View("CategoryForm", model);
            }

            await _store.CreateCategoryAsync(model.Name);
            TempData["AdminMessage"] = $"Category \"{model.Name}\" created.";
            return RedirectToAction(nameof(Categories));
        }

        [HttpGet("/Admin/Categories/{id:int}/Edit")]
        public async Task<IActionResult> EditCategory(int id)
        {
            var category = await _store.GetCategoryAsync(id);
            if (category == null)
            {
                TempData["AdminError"] = "That category could not be found.";
                return RedirectToAction(nameof(Categories));
            }

            var counts = await _store.GetCategoryCountsAsync();
            return View("CategoryForm", new CategoryFormViewModel
            {
                Id = category.Id,
                Name = category.Name,
                ProductCount = counts.TryGetValue(category.Id, out var count) ? count : 0
            });
        }

        [HttpPost("/Admin/Categories/{id:int}/Edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCategory(int id, CategoryFormViewModel model)
        {
            var category = await _store.GetCategoryAsync(id);
            if (category == null)
            {
                TempData["AdminError"] = "That category could not be found.";
                return RedirectToAction(nameof(Categories));
            }

            model.Id = id;
            await ValidateCategoryAsync(model);
            if (!ModelState.IsValid)
            {
                var counts = await _store.GetCategoryCountsAsync();
                model.ProductCount = counts.TryGetValue(id, out var count) ? count : 0;
                return View("CategoryForm", model);
            }

            await _store.UpdateCategoryAsync(id, model.Name);
            TempData["AdminMessage"] = $"Category \"{model.Name}\" saved.";
            return RedirectToAction(nameof(Categories));
        }

        [HttpPost("/Admin/Categories/{id:int}/Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var category = await _store.GetCategoryAsync(id);
            if (category == null)
            {
                TempData["AdminError"] = "That category could not be found.";
                return RedirectToAction(nameof(Categories));
            }

            var counts = await _store.GetCategoryCountsAsync();
            var productCount = counts.TryGetValue(id, out var count) ? count : 0;
            if (productCount > 0)
            {
                TempData["AdminError"] = $"\"{category.Name}\" still has {productCount} {(productCount == 1 ? "product" : "products")}. Move or delete those products before deleting the category.";
                return RedirectToAction(nameof(Categories));
            }

            try
            {
                await _store.DeleteCategoryAsync(id);
                TempData["AdminMessage"] = $"Deleted category \"{category.Name}\".";
            }
            catch (MySqlException ex) when (ex.Number == 1451)
            {
                TempData["AdminError"] = $"\"{category.Name}\" still has products. Move or delete those products before deleting the category.";
            }

            return RedirectToAction(nameof(Categories));
        }

        private async Task ValidateProductAsync(ProductFormViewModel model)
        {
            model.Name = (model.Name ?? string.Empty).Trim();
            model.Sku = (model.Sku ?? string.Empty).Trim();
            model.Description = (model.Description ?? string.Empty).Trim();

            if (!string.IsNullOrEmpty(model.Sku) && await _store.SkuExistsAsync(model.Sku, model.Id > 0 ? model.Id : null))
            {
                ModelState.AddModelError(nameof(model.Sku), "That SKU is already used by another product.");
            }

            if (model.CategoryId > 0 && await _store.GetCategoryAsync(model.CategoryId) == null)
            {
                ModelState.AddModelError(nameof(model.CategoryId), "Choose a valid category.");
            }
        }

        private async Task ValidateCategoryAsync(CategoryFormViewModel model)
        {
            model.Name = (model.Name ?? string.Empty).Trim();

            if (!string.IsNullOrEmpty(model.Name) && await _store.CategoryNameExistsAsync(model.Name, model.Id > 0 ? model.Id : null))
            {
                ModelState.AddModelError(nameof(model.Name), "A category with that name already exists.");
            }
        }

        private static Product ToProduct(ProductFormViewModel model)
        {
            return new Product
            {
                Id = model.Id,
                CategoryId = model.CategoryId,
                Name = model.Name,
                Sku = model.Sku,
                Price = Math.Round(model.Price, 2, MidpointRounding.AwayFromZero),
                Description = model.Description,
                Stock = model.Stock,
                Featured = model.Featured
            };
        }
    }
}
