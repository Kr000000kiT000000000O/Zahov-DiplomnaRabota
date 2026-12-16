using BikeStore.Data;
using BikeStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BikeStore.Controllers;

[Authorize, AutoValidateAntiforgeryToken]
public sealed class OrdersController(ApplicationDbContext db, UserManager<ApplicationUser> users) : Controller
{
    public async Task<IActionResult> Index()
    {
        bool staff = User.IsInRole("Admin") || User.IsInRole("Employee");
        var uid = users.GetUserId(User);
        var orders = await db.Orders.AsNoTracking().Include(o => o.Items).ThenInclude(i => i.Bicycle)
            .Where(o => staff || o.ApplicationUserId == uid).OrderByDescending(o => o.Id).ToListAsync();
        var rentals = await db.RentalReservations.AsNoTracking().Include(r => r.Bicycle)
            .Where(r => staff || r.ApplicationUserId == uid).OrderByDescending(r => r.Id).ToListAsync();
        return View(new History(orders, rentals, staff));
    }

    [HttpPost, Authorize(Roles = "Admin,Employee")]
    public async Task<IActionResult> Advance(int id, bool rental, int expected)
    {
        int changed = 0;
        if (rental && expected is >= 0 and <= 2)
        {
            var next = (RentalStatus)(expected + 1);
            changed = await db.RentalReservations
                .Where(r => r.Id == id && r.Status == (RentalStatus)expected &&
                    (expected != 1 || (r.StartDate <= DateTime.Today && r.EndDate > DateTime.Today)))
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, next));
        }
        else if (!rental && expected is 0 or 1)
        {
            var next = (OrderStatus)(expected + 1);
            changed = await db.Orders.Where(o => o.Id == id && o.Status == (OrderStatus)expected)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, next));
        }
        TempData["Notice"] = changed == 1 ? "Статусът е обновен." : "Проверете текущия статус и периода на наема.";
        return RedirectToAction(nameof(Index));
    }
}
