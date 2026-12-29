namespace FlowerShop.Application.Contracts;

public sealed class InventoryDuplicateDocumentException(string sourceKey) : Exception
{
    public string SourceKey { get; } = sourceKey;
}
