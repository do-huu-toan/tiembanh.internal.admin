using System.Net;
using System.Text.Json;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using WebPush;
using PushSubscriptionEntity = FlowerShop.Domain.Entities.PushSubscription;

namespace FlowerShop.Infrastructure.Notifications;

public class WebPushService(
    IConfiguration configuration,
    IPushSubscriptionRepository pushSubscriptionRepository,
    ILogger<WebPushService> logger) : IWebPushService
{
    public async Task NotifyNewOrderAsync(int orderId, string orderCode, string customerName, string status)
    {
        try
        {
            await NotifyNewOrderCoreAsync(orderId, orderCode, customerName, status);
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Failed to send new-order web push notification OrderId={OrderId} OrderCode={OrderCode}",
                orderId,
                orderCode);
        }
    }

    private async Task NotifyNewOrderCoreAsync(
        int orderId,
        string orderCode,
        string customerName,
        string status)
    {
        var subscriptions =
            await pushSubscriptionRepository.GetForOrderNotificationsAsync();

        if (subscriptions.Count == 0)
        {
            logger.LogInformation(
                "Skipping web push for OrderId={OrderId} because there are no active push subscriptions",
                orderId);
            return;
        }

        var payload = JsonSerializer.Serialize(new
        {
            title = "Đơn hàng mới",
            body = $"{orderCode} - {customerName} ({MapStatusLabel(status)})",
            tag = $"order-{orderId}",
            url = $"/orders/{orderId}",
            orderId,
            orderCode,
            status
        });

        await SendNotificationsAsync(subscriptions, payload, $"OrderId={orderId}");
    }

    public async Task<WebPushDeliveryResult> SendTestNotificationAsync(int userId, string title, string body, string url)
    {
        var subscriptions = await pushSubscriptionRepository.GetByUserAsync(userId);

        var payload = JsonSerializer.Serialize(new
        {
            title,
            body,
            tag = $"push-test-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}",
            url
        });

        return await SendNotificationsAsync(subscriptions, payload, $"TestUserId={userId}");
    }

    private async Task<WebPushDeliveryResult> SendNotificationsAsync(
        IReadOnlyCollection<PushSubscriptionEntity> subscriptions,
        string payload,
        string context)
    {
        var publicKey = configuration["WebPush:PublicKey"];
        var privateKey = configuration["WebPush:PrivateKey"];
        var subject = configuration["WebPush:Subject"];

        if (string.IsNullOrWhiteSpace(publicKey) || string.IsNullOrWhiteSpace(privateKey) || string.IsNullOrWhiteSpace(subject))
        {
            logger.LogWarning(
                "Skipping web push Context={Context} because WebPush configuration is incomplete",
                context);
            return new WebPushDeliveryResult(
                subscriptions.Count,
                0,
                0,
                subscriptions.Count,
                [new WebPushDeliveryFailure(string.Empty, null, "Configuration", "WebPush configuration is incomplete.")]);
        }

        if (subscriptions.Count == 0)
        {
            logger.LogInformation(
                "Skipping web push Context={Context} because there are no push subscriptions",
                context);
            return new WebPushDeliveryResult(0, 0, 0, 0, []);
        }

        var client = new WebPushClient();
        var vapidDetails = new VapidDetails(subject, publicKey, privateKey);
        var invalidEndpoints = new List<string>();
        var deliveredEndpoints = new List<string>();
        var failures = new List<WebPushDeliveryFailure>();
        var deliveredCount = 0;
        var failedCount = 0;

        foreach (var subscription in subscriptions)
        {
            try
            {
                var pushSubscription = new WebPush.PushSubscription(
                    subscription.Endpoint,
                    subscription.P256dh,
                    subscription.Auth);

                await client.SendNotificationAsync(pushSubscription, payload, vapidDetails);
                deliveredCount++;
                deliveredEndpoints.Add(subscription.Endpoint);
            }
            catch (WebPushException ex) when (ex.StatusCode == HttpStatusCode.Gone || ex.StatusCode == HttpStatusCode.NotFound)
            {
                logger.LogWarning(
                    ex,
                    "Removing invalid push subscription Endpoint={Endpoint} StatusCode={StatusCode}",
                    subscription.Endpoint,
                    ex.StatusCode);
                invalidEndpoints.Add(subscription.Endpoint);
            }
            catch (WebPushException ex)
            {
                logger.LogError(
                    ex,
                    "Push provider rejected notification Context={Context} Endpoint={Endpoint} StatusCode={StatusCode}",
                    context,
                    subscription.Endpoint,
                    ex.StatusCode);
                failedCount++;
                failures.Add(new WebPushDeliveryFailure(
                    GetProviderHost(subscription.Endpoint),
                    (int)ex.StatusCode,
                    ex.GetType().Name,
                    ex.Message));
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Failed to send web push notification Context={Context} Endpoint={Endpoint}",
                    context,
                    subscription.Endpoint);
                failedCount++;
                failures.Add(new WebPushDeliveryFailure(
                    GetProviderHost(subscription.Endpoint),
                    null,
                    ex.GetType().Name,
                    ex.Message));
            }
        }

        if (invalidEndpoints.Count > 0)
        {
            await pushSubscriptionRepository.DeleteByEndpointsAsync(invalidEndpoints);
        }

        if (deliveredCount > 0)
        {
            await pushSubscriptionRepository.MarkDeliveredAsync(
                deliveredEndpoints,
                DateTime.UtcNow);
        }

        logger.LogInformation(
            "Completed web push notification Context={Context} SubscriptionCount={SubscriptionCount} DeliveredCount={DeliveredCount} InvalidSubscriptionCount={InvalidSubscriptionCount} FailedCount={FailedCount}",
            context,
            subscriptions.Count,
            deliveredCount,
            invalidEndpoints.Count,
            failedCount);

        return new WebPushDeliveryResult(
            subscriptions.Count,
            deliveredCount,
            invalidEndpoints.Count,
            failedCount,
            failures);
    }

    private static string GetProviderHost(string endpoint)
    {
        return Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)
            ? uri.Host
            : "invalid-endpoint";
    }

    private static string MapStatusLabel(string status)
    {
        return status switch
        {
            "PENDING_APPROVAL" => "Chờ duyệt",
            "CREATED" => "Đã tạo",
            "PROCESSING" => "Đang xử lý",
            "DELIVERED" => "Đã giao",
            "COMPLETED" => "Hoàn thành",
            "CANCELLED" => "Đã hủy",
            _ => status
        };
    }
}
