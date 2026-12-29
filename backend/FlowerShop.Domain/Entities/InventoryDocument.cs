namespace FlowerShop.Domain.Entities;

public class InventoryDocument
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public int? OrderId { get; set; }
    public string? OrderCodeSnapshot { get; set; }
    public string? SourceKey { get; set; }
    public string? Note { get; set; }
    public DateTime OccurredAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public Order? Order { get; set; }
    public ICollection<InventoryDocumentLine> Lines { get; set; } = new List<InventoryDocumentLine>();
}
