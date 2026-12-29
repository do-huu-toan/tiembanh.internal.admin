namespace FlowerShop.Application.Contracts;

public interface IWebPushService
{
    Task NotifyNewOrderAsync(int orderId, string orderCode, string customerName, string status);
    Task<WebPushDeliveryResult> SendTestNotificationAsync(int userId, string title, string body, string url);
}

public record WebPushDeliveryResult(
    int SubscriptionCount,
    int DeliveredCount,
    int InvalidSubscriptionCount,
    int FailedCount,
    IReadOnlyList<WebPushDeliveryFailure> Failures);

public record WebPushDeliveryFailure(
    string ProviderHost,
    int? StatusCode,
    string ErrorType,
    string Message);
