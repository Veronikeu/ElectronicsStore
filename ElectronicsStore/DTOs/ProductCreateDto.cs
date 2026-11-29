namespace ElectronicsStore.DTOs;

public class ProductCreateDto
{
    public string Name { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public string Storage { get; set; } = string.Empty;
    public string Ram { get; set; } = string.Empty;
    public string Screen { get; set; } = string.Empty;
    public string Processor { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    // 🆕 Новые поля
    public string Weight { get; set; } = string.Empty;
    public string Material { get; set; } = string.Empty;
    public string Interfaces { get; set; } = string.Empty;
    public string Wireless { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string Article { get; set; } = string.Empty;
    public string Battery { get; set; } = string.Empty;
    public string Os { get; set; } = string.Empty;
    public int WarrantyMonths { get; set; } = 12;
    public int StockQuantity { get; set; } = 1;
    public decimal PurchasePrice { get; set; }
    public decimal RetailPrice { get; set; }
}

public class ProductUpdateDto
{
    public string Name { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public string Storage { get; set; } = string.Empty;
    public string Ram { get; set; } = string.Empty;
    public string Screen { get; set; } = string.Empty;
    public string Processor { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Weight { get; set; } = string.Empty;
    public string Material { get; set; } = string.Empty;
    public string Interfaces { get; set; } = string.Empty;
    public string Wireless { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string Article { get; set; } = string.Empty;
    public string Battery { get; set; } = string.Empty;
    public string Os { get; set; } = string.Empty;
    public int WarrantyMonths { get; set; } = 12;
    public decimal RetailPrice { get; set; }
}