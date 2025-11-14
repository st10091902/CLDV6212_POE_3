using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using ABC_Retail.Services;

namespace ABC_Retail.Controllers
{
    public class AccountController : Controller
    {
        private readonly SqlUserService _userService;

        public AccountController(SqlUserService userService)
        {
            _userService = userService;
        }

        [HttpGet]
        public IActionResult Login()
        {
            // If already logged in, skip login page and go where they belong
            var role = HttpContext.Session.GetString("Role");
            if (!string.IsNullOrEmpty(role))
            {
                return role == "Admin"
                    ? RedirectToAction("AdminDashboard", "Home")
                    : RedirectToAction("Index", "Home");
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(string username, string password)
        {
            var user = _userService.ValidateUser(username, password);

            if (user == null)
            {
                ViewBag.Error = "Invalid username or password.";
                return View();
            }

            // store minimal info in session
            HttpContext.Session.SetInt32("UserId", user.UserId);
            HttpContext.Session.SetString("Username", user.Username);
            HttpContext.Session.SetString("Role", user.RoleName);

            // redirect based on role
            if (user.RoleName == "Admin")
            {
                return RedirectToAction("AdminDashboard", "Home");
            }

            // customer
            return RedirectToAction("Index", "Home");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();

            // After logout, always go back to Login
            return RedirectToAction("Login", "Account");
        }
    }
}
