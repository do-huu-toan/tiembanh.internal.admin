namespace FlowerShop.Domain.Entities;

public class OrderImage
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public string ImageType { get; set; } = "REFERENCE";
    public DateTime CreatedAt { get; set; }

    public Order? Order { get; set; }
}
