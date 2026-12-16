using BikeStore.Data;
using BikeStore.Models;
using BikeStore.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BikeStore.Controllers;

[Authorize, AutoValidateAntiforgeryToken]
public sealed class CheckoutController(ApplicationDbContext db, InventoryService stock,
    IRentalPricingService pricing, UserManager<ApplicationUser> users) : Controller
{
    private IActionResult Reject(int id, string message)
    {
        TempData["Notice"] = message;
        return RedirectToAction("Details", "Bicycles", new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Buy(int id, int quantity)
    {
        if (!ModelState.IsValid || quantity is < 1 or > 10000)
            return Reject(id, "Въведете валидно количество.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var bike = await stock.LockBike(id);
        if (bike is null) return NotFound();
        int reserved = await stock.Reserved(id, DateTime.Today, DateTime.MaxValue);
        if (quantity > bike.StockQuantity - reserved)
            return Reject(id, $"Свободни за продажба бройки след резервациите: {Math.Max(0, bike.StockQuantity - reserved)}.");
        bike.StockQuantity -= quantity;
        var order = new Order
        {
            ApplicationUserId = users.GetUserId(User)!,
            TotalAmount = bike.SalePrice * quantity,
            Items = { new OrderItem { BicycleId = id, Quantity = quantity, UnitPrice = bike.SalePrice } }
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["Notice"] = $"Поръчка №{order.Id} е приета.";
        return RedirectToAction("Index", "Orders");
    }

    [HttpPost]
    public async Task<IActionResult> Rent(int id, DateTime start, DateTime end)
    {
        start = start.Date;
        end = end.Date;
        if (!ModelState.IsValid || start < DateTime.Today || end <= start || (end - start).Days > 30)
            return Reject(id, "Изберете от 1 до 30 дни с начало днес или по-късно.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var bike = await stock.LockBike(id);
        if (bike is null) return NotFound();
        if (!bike.CanBeRented || await stock.Reserved(id, start, end) >= bike.StockQuantity)
            return Reject(id, "Няма свободен велосипед за целия период.");
        var rental = new RentalReservation
        {
            ApplicationUserId = users.GetUserId(User)!, BicycleId = id,
            StartDate = start, EndDate = end,
            TotalPrice = pricing.Calculate(bike.DailyRentalPrice, start, end)
        };
        db.RentalReservations.Add(rental);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["Notice"] = $"Резервация №{rental.Id} очаква одобрение.";
        return RedirectToAction("Index", "Orders");
    }
}
