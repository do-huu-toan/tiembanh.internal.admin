namespace FlowerShop.Application.Contracts;

public sealed class InventoryValidationException(string message) : Exception(message);
