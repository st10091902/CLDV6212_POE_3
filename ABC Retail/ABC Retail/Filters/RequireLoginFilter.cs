using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ABC_Retail.Filters
{
    public class RequireLoginFilter : IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var httpContext = context.HttpContext;
            var username = httpContext.Session.GetString("Username");

            // If user is already logged in, allow
            if (!string.IsNullOrEmpty(username))
                return;

            // Read route data
            var controller = context.RouteData.Values["controller"]?.ToString();
            var action = context.RouteData.Values["action"]?.ToString();

            // Allow unauthenticated access to Login + Logout actions
            if (controller == "Account" &&
                (string.Equals(action, "Login", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(action, "Logout", StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            // (Optional) also allow Home/Error or static error pages if you have them
            if (controller == "Home" &&
                string.Equals(action, "Error", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // Otherwise redirect to login
            context.Result = new RedirectToActionResult("Login", "Account", null);
        }
    }
}
