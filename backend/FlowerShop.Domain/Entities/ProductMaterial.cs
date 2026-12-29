namespace FlowerShop.Domain.Entities;

public class ProductMaterial
{
    public int ProductId { get; set; }
    public int MaterialId { get; set; }
    public decimal Quantity { get; set; }
    public Product? Product { get; set; }
    public Material? Material { get; set; }
}
