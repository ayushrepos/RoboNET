using Microsoft.AspNetCore.Mvc;
using RoboNET.Data;
using RoboNET.Models;

namespace RoboNET.Controllers
{
    public class CategoryController : Controller
    {
        private readonly StoreRepository _store;

        public CategoryController(StoreRepository store)
        {
            _store = store;
        }

        public async Task<IActionResult> Index()
        {
            var model = new CategoryIndexViewModel
            {
                Categories = await _store.GetCategoriesAsync(),
                CategoryCounts = await _store.GetCategoryCountsAsync()
            };

            return View(model);
        }

        [HttpGet("/Category/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var category = await _store.GetCategoryAsync(id);
            if (category == null)
            {
                return NotFound();
            }

            var model = new CategoryDetailsViewModel
            {
                Categories = await _store.GetCategoriesAsync(),
                Category = category,
                Products = await _store.GetProductsByCategoryAsync(id)
            };

            return View(model);
        }
    }
}
