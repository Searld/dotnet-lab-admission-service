using AdmissionService.AdminPanel.Filters;
using AdmissionService.AdminPanel.Models;
using AdmissionService.AdminPanel.Services;
using Microsoft.AspNetCore.Mvc;

namespace AdmissionService.AdminPanel.Controllers;

[StaffAuthorize]
public class ManagersController(BackendApi api) : Controller
{
    [HttpGet]
    [AdminOnly]
    public IActionResult Create()
    {
        return View(new CreateManagerViewModel
        {
            Message = TempData["Message"] as string
        });
    }

    [HttpPost]
    [AdminOnly]
    public async Task<IActionResult> Create(CreateManagerViewModel model)
    {
        var err = await api.CreateManagerAsync(model);
        if (err is not null)
        {
            model.Error = err;
            return View(model);
        }

        TempData["Message"] = "Менеджер создан";
        return RedirectToAction("Create");
    }
}
