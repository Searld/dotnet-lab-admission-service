using AdmissionService.AdminPanel.Filters;
using AdmissionService.AdminPanel.Models;
using AdmissionService.AdminPanel.Services;
using Microsoft.AspNetCore.Mvc;

namespace AdmissionService.AdminPanel.Controllers;

[StaffAuthorize]
[AdminOnly]
public class DictionaryController(BackendApi api) : Controller
{
    public async Task<IActionResult> Index()
    {
        return View(new DictionaryViewModel
        {
            Statuses = await api.GetImportStatusesAsync(),
            Message = TempData["Message"] as string,
            Error = TempData["Error"] as string
        });
    }

    [HttpPost]
    public async Task<IActionResult> Import(string type)
    {
        var err = await api.ImportDictionaryAsync(type);
        TempData["Error"] = err;
        TempData["Message"] = err is null ? $"Импорт {type} запущен" : null;
        return RedirectToAction("Index");
    }
}
