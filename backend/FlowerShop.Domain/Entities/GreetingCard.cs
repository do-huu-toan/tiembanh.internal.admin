namespace FlowerShop.Domain.Entities;

public class GreetingCard
{
    public int Id { get; set; }
    public string? PublicToken { get; set; }
    public int? OrderId { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string RecipientName { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string ThemeKey { get; set; } = "botanical";
    public string? MusicUrl { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImageThumbnailUrl { get; set; }
    public string Status { get; set; } = "Draft";
    public DateTime? ExpiresAtUtc { get; set; }
    public int OpenCount { get; set; }
    public DateTime? FirstOpenedAtUtc { get; set; }
    public DateTime? LastOpenedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

