using AdmissionService.AdminPanel.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AdmissionService.AdminPanel.Filters;

public class StaffAuthorizeAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var session = context.HttpContext.Session;
        if (string.IsNullOrEmpty(session.GetString(SessionKeys.Token)))
        {
            context.Result = new RedirectToActionResult("Login", "Account", null);
            return;
        }

        var role = session.GetString(SessionKeys.Role);
        if (role is not ("Manager" or "HeadManager" or "Administrator"))
        {
            context.Result = new RedirectToActionResult("Login", "Account", null);
        }
    }
}

public class AdminOnlyAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (context.HttpContext.Session.GetString(SessionKeys.Role) != "Administrator")
        {
            context.Result = new ContentResult { Content = "Доступ только для администратора." };
        }
    }
}
