using BikeStore.Data;
using BikeStore.Models;
using Microsoft.EntityFrameworkCore;

namespace BikeStore.Services;

public sealed class InventoryService(ApplicationDbContext db)
{
    // A rental occupies [start, end). Returns and pickups can share a date.
    public static int Peak(IEnumerable<RentalReservation> bookings)
    {
        var changes = new SortedDictionary<DateTime, int>();
        foreach (var r in bookings)
        {
            if (r.Status is RentalStatus.Cancelled or RentalStatus.Returned) continue;
            changes[r.StartDate] = changes.GetValueOrDefault(r.StartDate) + 1;
            changes[r.EndDate] = changes.GetValueOrDefault(r.EndDate) - 1;
        }
        int peak = 0, count = 0;
        foreach (int delta in changes.Values)
        {
            count += delta;
            peak = Math.Max(peak, count);
        }
        return peak;
    }

    public async Task<int> Reserved(int id, DateTime from, DateTime until)
    {
        var bookings = await db.RentalReservations.AsNoTracking()
            .Where(r => r.BicycleId == id && r.StartDate < until && r.EndDate > from)
            .ToListAsync();
        return Peak(bookings);
    }

    // Serialize stock decisions per model, including purchases competing with rentals.
    public Task<Bicycle?> LockBike(int id) => db.Bicycles
        .FromSqlInterpolated($"SELECT * FROM [Bicycles] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {id}")
        .SingleOrDefaultAsync();
}
