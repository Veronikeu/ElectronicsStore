namespace ElectronicsStore.DTOs;

public class CreateClaimDto
{
    public int SaleId { get; set; }
    public string Description { get; set; } = string.Empty;
}