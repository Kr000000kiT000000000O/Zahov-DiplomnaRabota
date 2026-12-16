using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BikeStore.Models;
public class Bicycle
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Въведи име на модел."), StringLength(120, ErrorMessage = "Името е до 120 знака.")]
    public string Name { get; set; } = string.Empty;
    [Required(ErrorMessage = "Въведи марка."), StringLength(80, ErrorMessage = "Марката е до 80 знака.")]
    public string Brand { get; set; } = string.Empty;
    [StringLength(1500, ErrorMessage = "Описанието е до 1500 знака.")]
    public string? Description { get; set; }
    [Range(0.01, 1000000, ErrorMessage = "Въведи продажна цена между 0,01 и 1 000 000 евро.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal SalePrice { get; set; }
    [Range(0.01, 100000, ErrorMessage = "Въведи дневна тарифа между 0,01 и 100 000 евро.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal DailyRentalPrice { get; set; }
    [Range(0, 100000, ErrorMessage = "Въведи наличност от 0 до 100 000 броя.")]
    public int StockQuantity { get; set; }
    public bool CanBeRented { get; set; }
    [StringLength(500)]
    public string? ImageUrl { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Избери категория.")]
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public ICollection<RentalReservation> Reservations { get; set; } = new List<RentalReservation>();
}
