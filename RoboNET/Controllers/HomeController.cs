using Microsoft.AspNetCore.Mvc;
using RoboNET.Data;
using RoboNET.Models;
using System.Diagnostics;

namespace RoboNET.Controllers
{
    public class HomeController : Controller
    {
        private readonly StoreRepository _store;

        public HomeController(StoreRepository store)
        {
            _store = store;
        }

        public async Task<IActionResult> Index()
        {
            var model = new HomeViewModel
            {
                Categories = await _store.GetCategoriesAsync(),
                CategoryCounts = await _store.GetCategoryCountsAsync(),
                FeaturedProducts = await _store.GetFeaturedProductsAsync(10)
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
