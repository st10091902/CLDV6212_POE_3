using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ABC_Retail.Filters
{
    // Usage: [AdminOnly] on controllers/actions
    public class AdminOnlyAttribute : Attribute, IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var role = context.HttpContext.Session.GetString("Role");

            if (!string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                // Not admin → send to home (or a 403 page if you prefer)
                context.Result = new RedirectToActionResult("Index", "Home", null);
            }
        }
    }
}
