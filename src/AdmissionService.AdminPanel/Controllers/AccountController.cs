using AdmissionService.AdminPanel.Models;
using AdmissionService.AdminPanel.Services;
using Microsoft.AspNetCore.Mvc;

namespace AdmissionService.AdminPanel.Controllers;

public class AccountController(BackendApi api) : Controller
{
    [HttpGet]
    public IActionResult Login() => View(new LoginViewModel());

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        var auth = await api.LoginAsync(model.Email, model.Password);
        if (auth is null || auth.Role != "Administrator")
        {
            model.Error = "Неверный логин/пароль или роль не подходит для админки";
            return View(model);
        }

        HttpContext.Session.SetString(SessionKeys.Token, auth.AccessToken);
        HttpContext.Session.SetString(SessionKeys.UserId, auth.UserId.ToString());
        HttpContext.Session.SetString(SessionKeys.Role, auth.Role);
        HttpContext.Session.SetString(SessionKeys.Email, auth.Email);
        HttpContext.Session.SetString(SessionKeys.Name, $"{auth.LastName} {auth.FirstName}");

        return RedirectToAction("Index", "Home");
    }

    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Login");
    }
}
