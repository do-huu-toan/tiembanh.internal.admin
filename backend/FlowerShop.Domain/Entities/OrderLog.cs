namespace FlowerShop.Domain.Entities;

public class OrderLog
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;

    public Order? Order { get; set; }
}
