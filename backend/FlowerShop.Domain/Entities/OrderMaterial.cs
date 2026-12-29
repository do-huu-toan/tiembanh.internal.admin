namespace FlowerShop.Domain.Entities;

public class OrderMaterial
{
    public int OrderId { get; set; }
    public int MaterialId { get; set; }
    public decimal Quantity { get; set; }
    public bool IsReserved { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public Order? Order { get; set; }
    public Material? Material { get; set; }
}
