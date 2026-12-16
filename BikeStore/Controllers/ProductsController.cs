using BikeStore.Data;
using BikeStore.Models;
using BikeStore.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BikeStore.Controllers;

[Authorize(Roles = "Admin"), AutoValidateAntiforgeryToken]
public sealed class ProductsController(ApplicationDbContext db, InventoryService stock) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Bicycles.AsNoTracking().OrderBy(b => b.Name).ToListAsync());

    private async Task<IActionResult> Editor(Bicycle bike)
    {
        ViewBag.Categories = new SelectList(await db.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name");
        return View("Edit", bike);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id = 0)
    {
        if (id == 0) return await Editor(new Bicycle());
        var bike = await db.Bicycles.FindAsync(id);
        if (bike is null) return NotFound();
        bike.Name = bike.Label();
        bike.Brand = bike.Maker();
        bike.Description = bike.Description?.StartsWith("Примерен ") == true ? bike.Story() : bike.Description;
        return await Editor(bike);
    }

    [HttpPost]
    public async Task<IActionResult> Save(int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var bike = id == 0 ? new Bicycle() : await stock.LockBike(id);
        if (bike is null) return NotFound();
        string oldName = bike.Name, oldBrand = bike.Brand;
        string displayName = bike.Label(), displayBrand = bike.Maker();
        await TryUpdateModelAsync(bike, "", b => b.Name, b => b.Brand, b => b.CategoryId,
            b => b.Description, b => b.SalePrice, b => b.DailyRentalPrice,
            b => b.StockQuantity, b => b.CanBeRented, b => b.ImageUrl);
        if (bike.ImageUrl != null && !BikePresentation.Photos.ContainsKey(bike.ImageUrl))
            ModelState.AddModelError("", "Избери снимка от списъка.");
        ModelState.Remove(nameof(Bicycle.Category));
        if (!await db.Categories.AnyAsync(c => c.Id == bike.CategoryId))
            ModelState.AddModelError("", "Изберете съществуваща категория.");
        if (id != 0 && bike.StockQuantity < await stock.Reserved(id, DateTime.Today, DateTime.MaxValue))
            ModelState.AddModelError("", "Има повече резервирани бройки от въведената наличност.");
        if (!ModelState.IsValid) return await Editor(bike);
        // Preserve the original catalogue identifiers when only prices or stock change.
        if (id != 0 && bike.Name == displayName) bike.Name = oldName;
        if (id != 0 && bike.Brand == displayBrand) bike.Brand = oldBrand;
        if (id == 0) db.Bicycles.Add(bike);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["Notice"] = "Моделът е запазен.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var bike = await stock.LockBike(id);
        if (bike is null) return NotFound();
        if (await db.OrderItems.AnyAsync(i => i.BicycleId == id) ||
            await db.RentalReservations.AnyAsync(r => r.BicycleId == id))
            TempData["Notice"] = "Моделът има история и не може да бъде изтрит.";
        else
        {
            db.Bicycles.Remove(bike);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            TempData["Notice"] = "Моделът е изтрит.";
        }
        return RedirectToAction(nameof(Index));
    }
}
