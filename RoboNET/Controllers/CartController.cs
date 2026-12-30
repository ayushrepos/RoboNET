using Microsoft.AspNetCore.Mvc;
using RoboNET.Data;
using RoboNET.Models;
using RoboNET.Services;

namespace RoboNET.Controllers
{
    public class CartController : Controller
    {
        private readonly StoreRepository _store;

        public CartController(StoreRepository store)
        {
            _store = store;
        }

        public async Task<IActionResult> Index()
        {
            var cart = Cart.Get(HttpContext.Session);
            var items = new List<CartItem>();

            foreach (var entry in cart)
            {
                var product = await _store.GetProductAsync(entry.Key);
                if (product == null)
                {
                    continue;
                }

                items.Add(new CartItem
                {
                    Product = product,
                    Quantity = entry.Value
                });
            }

            return View(new CartViewModel { Items = items });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int quantity = 1)
        {
            var product = await _store.GetProductAsync(productId);
            if (product != null && product.Stock > 0)
            {
                Cart.Add(HttpContext.Session, productId, Math.Clamp(quantity, 1, product.Stock));
                CheckoutSession.ClearOtp(HttpContext.Session);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int productId, int quantity)
        {
            var product = await _store.GetProductAsync(productId);
            if (product == null)
            {
                Cart.Remove(HttpContext.Session, productId);
            }
            else
            {
                Cart.SetQuantity(HttpContext.Session, productId, Math.Clamp(quantity, 0, Math.Max(0, product.Stock)));
            }

            CheckoutSession.ClearOtp(HttpContext.Session);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int productId)
        {
            Cart.Remove(HttpContext.Session, productId);
            CheckoutSession.ClearOtp(HttpContext.Session);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult PlaceOrder()
        {
            CheckoutSession.ClearOtp(HttpContext.Session);
            if (Cart.Get(HttpContext.Session).Count > 0)
            {
                return RedirectToAction("Index", "Checkout");
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
