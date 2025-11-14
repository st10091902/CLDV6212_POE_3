using ABC_Retail.Models;
using ABC_Retail.Services;
using Microsoft.AspNetCore.Mvc;

namespace ABC_Retail.Controllers
{
    public class OrdersController : Controller
    {
        private readonly OrdersService _ordersService;

        public OrdersController(OrdersService ordersService)
        {
            _ordersService = ordersService;
        }

        public IActionResult Index()
        {
            // simple role check; adjust key if your session uses a different name
            var role = HttpContext.Session.GetString("Role");
            if (!string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("Index", "Home");
            }

            var orders = _ordersService.GetAllOrders();
            return View(orders);
        }

        [HttpPost]
        public IActionResult MarkProcessed(int id)
        {
            var role = HttpContext.Session.GetString("Role");
            if (!string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("Index", "Home");
            }

            _ordersService.UpdateStatus(id, "PROCESSED");
            return RedirectToAction("Index");
        }
    }
}
