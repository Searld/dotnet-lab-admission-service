using AdmissionService.AdminPanel.Filters;
using AdmissionService.AdminPanel.Services;
using Microsoft.AspNetCore.Mvc;

namespace AdmissionService.AdminPanel.Controllers;

[StaffAuthorize]
public class HomeController : Controller
{
    public IActionResult Index()
    {
        ViewBag.Role = HttpContext.Session.GetString(SessionKeys.Role);
        ViewBag.Name = HttpContext.Session.GetString(SessionKeys.Name);
        return View();
    }

    public IActionResult Error() => View();
}
