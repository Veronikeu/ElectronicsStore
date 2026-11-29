namespace ElectronicsStore.DTOs;

public class CreateMultiSaleDto
{
    public List<SaleItemDto> Items { get; set; } = new();
    public string BuyerFullName { get; set; } = string.Empty;
    public string BuyerPhone { get; set; } = string.Empty;
    public int WarrantyMonths { get; set; } = 12;
}

public class SaleItemDto
{
    public int ProductId { get; set; }
    public int Quantity { get; set; } = 1;
}