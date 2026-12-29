namespace FlowerShop.Application.Dtos;

public sealed record GreetingCardUpsertRequest(
    int? OrderId,
    string SenderName,
    string RecipientName,
    string Message,
    string ThemeKey,
    string? MusicUrl,
    DateTime? ExpiresAtUtc);

public sealed record GreetingCardResponse(
    int Id,
    string? PublicToken,
    int? OrderId,
    string SenderName,
    string RecipientName,
    string Message,
    string ThemeKey,
    string? MusicUrl,
    string? ImageUrl,
    string? ImageThumbnailUrl,
    string Status,
    DateTime? ExpiresAtUtc,
    int OpenCount,
    DateTime? FirstOpenedAtUtc,
    DateTime? LastOpenedAtUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record PublicGreetingCardResponse(
    string SenderName,
    string RecipientName,
    string Message,
    string ThemeKey,
    string? MusicUrl,
    string? ImageUrl);
