using System.Diagnostics;
using BikeStore.Models;
using Microsoft.AspNetCore.Mvc;

namespace BikeStore.Controllers;
public sealed class HomeController : Controller
{
    public async Task<IActionResult> Index([FromServices] BikeStore.Services.IBicycleCatalogService catalog) =>
        View(await catalog.SearchAsync(null, null, HttpContext.RequestAborted));
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel
    {
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
    });
}
