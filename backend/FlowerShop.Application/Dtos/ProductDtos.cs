namespace FlowerShop.Application.Dtos;

public record ProductUpsertRequest(string Name, decimal Price, string? Description);
