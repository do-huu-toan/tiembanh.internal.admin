namespace FlowerShop.Domain.Entities;

public class MaterialBalance
{
    public int MaterialId { get; set; }
    public decimal OnHand { get; set; }
    public decimal Reserved { get; set; }
    public DateTime UpdatedAt { get; set; }
    public Material? Material { get; set; }
}
