namespace FlowerShop.Application.Dtos;

public record CashTransactionUpsertRequest(
    string Type,
    string? Category,
    decimal Amount,
    string? Description,
    DateTime TransactionDate,
    int? TagId = null,
    bool UpdateTag = false);

public sealed record CashTransactionTagCreateRequest(string Type, string Name, string Color);
public sealed record CashTransactionTagColorRequest(string Color);
public sealed record CashTransactionTagUpdateRequest(string Name, string Color);
public sealed record CashTransactionTagResponse(int Id, string Type, string Name, string Color);
public sealed record CashTransactionTagSummaryItem(
    int? TagId,
    string Name,
    string Color,
    decimal Amount,
    int Count,
    decimal Percentage);
public sealed record CashTransactionTagSummaryResponse(
    int Year,
    int Month,
    string Type,
    decimal TotalAmount,
    int TransactionCount,
    IReadOnlyList<CashTransactionTagSummaryItem> Items);
