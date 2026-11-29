namespace ElectronicsStore.DTOs;

public class SaleDto
{
    public int Id { get; set; }
    public DateTime SaleDate { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductModel { get; set; } = string.Empty;
    public string ProductSerial { get; set; } = string.Empty;
    public int SellerId { get; set; }
    public string SellerName { get; set; } = string.Empty;
    public string BuyerFullName { get; set; } = string.Empty;
    public string BuyerPhone { get; set; } = string.Empty;
    public decimal TotalSum { get; set; }
    public DateTime WarrantyStart { get; set; }
    public DateTime WarrantyEnd { get; set; }
}