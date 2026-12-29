namespace FlowerShop.Domain.Entities;

public class InventoryDocumentLine
{
    public int Id { get; set; }
    public int InventoryDocumentId { get; set; }
    public int MaterialId { get; set; }
    public decimal QuantityDelta { get; set; }
    public decimal? InputQuantity { get; set; }
    public string? InputUnit { get; set; }
    public decimal? ConversionFactor { get; set; }
    public InventoryDocument? InventoryDocument { get; set; }
    public Material? Material { get; set; }
}
