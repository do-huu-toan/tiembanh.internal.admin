namespace FlowerShop.Domain.Entities;

public class CashTransactionTag
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string NameKey { get; set; } = string.Empty;
    public string Color { get; set; } = "#8A9A86";
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
}
