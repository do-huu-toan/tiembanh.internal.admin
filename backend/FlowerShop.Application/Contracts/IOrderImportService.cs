using FlowerShop.Application.Dtos;

namespace FlowerShop.Application.Contracts;

public sealed record OrderImportFile(string FileName, long Length, Stream Content);

public interface IOrderImportService
{
    Task<OrderImportPreviewResult> PreviewAsync(OrderImportFile file);
}

public sealed class OrderImportPreviewResult
{
    public bool Success { get; init; }
    public OrderImportPreviewResponse? Preview { get; init; }
    public byte[]? ErrorFileBytes { get; init; }
    public string? ErrorFileName { get; init; }
    public string ContentType { get; init; } = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public string? ErrorMessage { get; init; }
}
