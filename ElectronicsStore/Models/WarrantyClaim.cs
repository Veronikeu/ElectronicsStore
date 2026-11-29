namespace ElectronicsStore.Models;

public class WarrantyClaim
{
    public int Id { get; set; }
    public int SaleId { get; set; }
    public Sale? Sale { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "Принято";
    public string? Resolution { get; set; }
    public DateTime? ClosedAt { get; set; }
}