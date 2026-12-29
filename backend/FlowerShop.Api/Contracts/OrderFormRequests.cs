using Microsoft.AspNetCore.Http;

namespace FlowerShop.Api.Contracts;

public sealed class PublicOrderRequest
{
    public string CustomerName { get; set; } = string.Empty;
    public string? OrderSource { get; set; }
    public DateTime? DeliveryTime { get; set; }
    public List<IFormFile> ReferenceImages { get; set; } = [];
    public decimal DepositAmount { get; set; }
    public string? CustomerPhone { get; set; }
    public string? Note { get; set; }
}

public sealed record OrderImportPreviewRequest(IFormFile File);
