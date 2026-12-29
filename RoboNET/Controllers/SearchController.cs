using Microsoft.AspNetCore.Mvc;
using RoboNET.Data;
using RoboNET.Models;

namespace RoboNET.Controllers
{
    public class SearchController : Controller
    {
        private readonly StoreRepository _store;

        public SearchController(StoreRepository store)
        {
            _store = store;
        }

        public async Task<IActionResult> Index(string? q)
        {
            var query = (q ?? string.Empty).Trim();

            return View(new SearchViewModel
            {
                Categories = await _store.GetCategoriesAsync(),
                Query = query,
                Products = await _store.SearchProductsAsync(query)
            });
        }
    }
}
