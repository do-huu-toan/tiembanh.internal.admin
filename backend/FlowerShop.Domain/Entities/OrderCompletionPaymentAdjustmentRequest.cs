namespace FlowerShop.Domain.Entities;

public class OrderCompletionPaymentAdjustmentRequest
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public decimal OriginalCompletionPaymentAmount { get; set; }
    public decimal RequestedCompletionPaymentAmount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = "PENDING";
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewedBy { get; set; }

    public Order? Order { get; set; }
}
