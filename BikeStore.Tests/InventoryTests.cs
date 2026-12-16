using BikeStore.Models;
using BikeStore.Services;
using Xunit;

namespace BikeStore.Tests;
public class InventoryTests
{
    private static RentalReservation R(int start, int end, RentalStatus status = RentalStatus.Pending)
        => new() { StartDate = new DateTime(2027, 1, start), EndDate = new DateTime(2027, 1, end), Status = status };

    [Fact] public void AdjacentRentalsReuseOneBike() =>
        Assert.Equal(1, InventoryService.Peak(new[] { R(1, 3), R(3, 5) }));

    [Fact] public void CountsLargestConcurrentGroup() =>
        Assert.Equal(2, InventoryService.Peak(new[] { R(1, 7), R(2, 4), R(4, 6, RentalStatus.Approved) }));

    [Fact] public void FinishedBookingsDoNotBlockStock() =>
        Assert.Equal(0, InventoryService.Peak(new[] { R(1, 3, RentalStatus.Returned), R(1, 3, RentalStatus.Cancelled) }));

    [Fact] public void EmptyCalendarNeedsNoBikes() =>
        Assert.Equal(0, InventoryService.Peak(Array.Empty<RentalReservation>()));
}
