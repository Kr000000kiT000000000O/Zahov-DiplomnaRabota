namespace BikeStore.Models;

public record CartLine(int Id, Bicycle? Bike, int Quantity, int Available)
{
    public decimal Total => (Bike?.SalePrice ?? 0m) * Quantity;
    public string Name => Bike?.Label() ?? "Премахнат модел";
}
