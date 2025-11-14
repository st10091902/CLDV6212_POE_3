using ABC_Retail.Helpers;
using ABC_Retail.Models;
using ABC_Retail.Services;
using Microsoft.AspNetCore.Mvc;

namespace ABC_Retail.Controllers
{
    public class CartController : Controller
    {
        private const string CartSessionKey = "Cart";
        private readonly OrdersService _ordersService;

        public CartController(OrdersService ordersService)
        {
            _ordersService = ordersService;
        }

        private List<CartItem> GetCart()
        {
            var cart = HttpContext.Session.GetObject<List<CartItem>>(CartSessionKey);
            return cart ?? new List<CartItem>();
        }

        private void SaveCart(List<CartItem> cart)
        {
            HttpContext.Session.SetObject(CartSessionKey, cart);
        }

        public IActionResult Index()
        {
            var cart = GetCart();
            return View(cart);
        }

        // This will be called when user clicks "Add to cart" on a product
        [HttpPost]
        public IActionResult Add(string productName, decimal price, int quantity = 1)
        {
            var cart = GetCart();

            var existing = cart.FirstOrDefault(c => c.ProductName == productName);
            if (existing == null)
            {
                cart.Add(new CartItem
                {
                    ProductName = productName,
                    Quantity = quantity,
                    UnitPrice = price
                });
            }
            else
            {
                existing.Quantity += quantity;
            }

            SaveCart(cart);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Remove(string productName)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductName == productName);
            if (item != null)
            {
                cart.Remove(item);
                SaveCart(cart);
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Checkout()
        {
            
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
            {
                // Not logged in – send to login
                return RedirectToAction("Login", "Account");
            }

            var cart = GetCart();
            if (!cart.Any())
            {
                TempData["CartMessage"] = "Your cart is empty.";
                return RedirectToAction("Index");
            }

            int orderId = _ordersService.CreateOrder(username, cart);

            // clear cart
            SaveCart(new List<CartItem>());

            return View("OrderPlaced", orderId);
        }
    }
}
