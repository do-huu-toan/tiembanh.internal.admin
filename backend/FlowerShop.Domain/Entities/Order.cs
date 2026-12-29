namespace FlowerShop.Domain.Entities;

public class Order
{
    public int Id { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public string OrderSource { get; set; } = "WALK_IN";
    public string? DeliveryType { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerPhone { get; set; }
    public string? CustomerAddress { get; set; }
    public DateTime? DeliveryTime { get; set; }
    public string Status { get; set; } = "CREATED";
    public bool IsInventoryTracked { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DepositAmount { get; set; }
    public string DepositPaymentMethod { get; set; } = "CASH";
    public decimal? CompletionPaymentAmount { get; set; }
    public string? CompletionPaymentMethod { get; set; }
    public decimal TotalPaidAmount { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public ICollection<OrderImage> Images { get; set; } = new List<OrderImage>();
    public ICollection<OrderLog> Logs { get; set; } = new List<OrderLog>();
    public ICollection<OrderCompletionPaymentAdjustmentRequest> CompletionPaymentAdjustmentRequests { get; set; } = new List<OrderCompletionPaymentAdjustmentRequest>();
}
