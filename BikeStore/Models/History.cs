namespace BikeStore.Models;
public record History(List<Order> Orders, List<RentalReservation> Rentals, bool Staff);
