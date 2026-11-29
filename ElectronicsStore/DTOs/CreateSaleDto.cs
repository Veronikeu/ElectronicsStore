namespace ElectronicsStore.DTOs;

public class CreateSaleDto
{
    public int ProductId { get; set; }
    public string BuyerFullName { get; set; } = string.Empty;
    public string BuyerPhone { get; set; } = string.Empty;
    public int WarrantyMonths { get; set; } = 12;
}