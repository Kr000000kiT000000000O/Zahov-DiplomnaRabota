using BikeStore.Data;
using BikeStore.Models;
using BikeStore.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BikeStore.Controllers;

[AutoValidateAntiforgeryToken]
public sealed class CartController(ApplicationDbContext db, ShoppingCart cart,
    InventoryService inventory, UserManager<ApplicationUser> users) : Controller
{
    private IActionResult Back(string message)
    {
        TempData["Notice"] = message;
        return RedirectToAction(nameof(Index));
    }

    private async Task<int> Free(Bicycle bike) => Math.Max(0, bike.StockQuantity -
        await inventory.Reserved(bike.Id, DateTime.Today, DateTime.MaxValue));

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var items = cart.Read();
        var rows = new List<CartLine>();
        foreach (var (id, quantity) in items)
        {
            var bike = await db.Bicycles.AsNoTracking().Include(b => b.Category)
                .SingleOrDefaultAsync(b => b.Id == id);
            rows.Add(new(id, bike, quantity, bike == null ? 0 : await Free(bike)));
        }
        return View(rows);
    }

    [HttpPost]
    public async Task<IActionResult> Add(int id, int quantity, bool replace = false)
    {
        var items = cart.Read();
        if (!ModelState.IsValid || quantity is < 1 or > 10000)
            return Back("Въведи валиден брой велосипеди.");
        var bike = await db.Bicycles.FindAsync(id);
        if (bike == null) return Back("Моделът вече не е в каталога.");
        int requested = quantity + (replace ? 0 : items.GetValueOrDefault(id));
        int available = Math.Min(10000, await Free(bike));
        if (requested > available)
            return Back(available == 0 ? $"{bike.Label()} · Очаква се скоро" :
                $"{bike.Label()} · Свободни за покупка: {available} бр.");
        items[id] = requested;
        cart.Save(items);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult Remove(int id)
    {
        var items = cart.Read();
        items.Remove(id);
        cart.Save(items);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize]
    public async Task<IActionResult> Place()
    {
        var items = cart.Read();
        if (items.Count == 0) return Back("Количката е празна.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var order = new Order { ApplicationUserId = users.GetUserId(User)! };
        foreach (var (id, quantity) in items.OrderBy(i => i.Key))
        {
            var bike = await inventory.LockBike(id);
            if (bike == null || quantity is < 1 or > 10000 || quantity > await Free(bike))
                return Back("Наличността е променена. Прегледай количката си.");
            bike.StockQuantity -= quantity;
            order.Items.Add(new OrderItem { BicycleId = id, Quantity = quantity, UnitPrice = bike.SalePrice });
            order.TotalAmount += quantity * bike.SalePrice;
        }
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        cart.Save(new());
        TempData["Notice"] = $"Поръчка №{order.Id} е приета.";
        return RedirectToAction("Index", "Orders");
    }
}
