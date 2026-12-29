namespace FlowerShop.Application.Dtos;

public record CustomerResponse(int Id, string FullName, string Phone, string? Address, DateTime CreatedAt, DateTime UpdatedAt);

public record CustomerUpsertRequest(string FullName, string Phone, string? Address);
