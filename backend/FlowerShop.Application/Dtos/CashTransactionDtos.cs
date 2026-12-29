namespace FlowerShop.Application.Dtos;

public record CashTransactionUpsertRequest(
    string Type,
    string Category,
    decimal Amount,
    string? Description,
    DateTime TransactionDate);
