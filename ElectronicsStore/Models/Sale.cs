namespace ElectronicsStore.Models;

public class Sale
{
    public int Id { get; set; }
    public DateTime SaleDate { get; set; } = DateTime.UtcNow;
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int SellerId { get; set; }
    public User? Seller { get; set; }
    public string BuyerFullName { get; set; } = string.Empty;
    public string BuyerPhone { get; set; } = string.Empty;
    public decimal TotalSum { get; set; }
    public DateTime WarrantyStart { get; set; }
    public DateTime WarrantyEnd { get; set; }

    public ICollection<WarrantyClaim> WarrantyClaims { get; set; } = new List<WarrantyClaim>();
}