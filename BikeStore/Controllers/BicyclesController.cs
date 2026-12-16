using BikeStore.Services;
using Microsoft.AspNetCore.Mvc;

namespace BikeStore.Controllers;
public sealed class BicyclesController : Controller
{
    private readonly IBicycleCatalogService _catalog;
    private readonly BikeStore.Data.ApplicationDbContext _db;
    public BicyclesController(IBicycleCatalogService catalog, BikeStore.Data.ApplicationDbContext db)
    {
        _catalog = catalog;
        _db = db;
    }
    public async Task<IActionResult> Index(string? search, int? categoryId, CancellationToken ct)
    {
        ViewData["Categories"] = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _db.Categories.OrderBy(c => c.Name).ToList(), "Id", "Name", categoryId);
        ViewData["Search"] = search;
        return View(await _catalog.SearchAsync(search, categoryId, ct));
    }
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var bicycle = await _catalog.GetByIdAsync(id, ct);
        return bicycle is null ? NotFound() : View(bicycle);
    }
}
