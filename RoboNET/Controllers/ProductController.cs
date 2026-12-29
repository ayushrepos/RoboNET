using Microsoft.AspNetCore.Mvc;
using RoboNET.Data;
using RoboNET.Models;

namespace RoboNET.Controllers
{
    public class ProductController : Controller
    {
        private readonly StoreRepository _store;

        public ProductController(StoreRepository store)
        {
            _store = store;
        }

        [HttpGet("/Product/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var product = await _store.GetProductAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            var related = (await _store.GetProductsByCategoryAsync(product.CategoryId))
                .Where(item => item.Id != product.Id)
                .Take(4)
                .ToList();

            return View(new ProductDetailsViewModel
            {
                Categories = await _store.GetCategoriesAsync(),
                Product = product,
                RelatedProducts = related
            });
        }
    }
}
