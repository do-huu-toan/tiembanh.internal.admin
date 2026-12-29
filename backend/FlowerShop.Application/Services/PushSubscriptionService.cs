using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Services;

public sealed class PushSubscriptionService(
    IPushSubscriptionRepository pushSubscriptionRepository,
    IWebPushService webPushService) : IPushSubscriptionService
{
    private const string DefaultTestTitle = "Kiểm tra thông báo";
    private const string DefaultTestBody = "Web Push của Tiệm Hoa Hihi đang hoạt động.";
    private const string DefaultTestUrl = "/dashboard";

    public async Task<ApplicationResult<bool>> SaveAsync(
        int userId,
        string? userAgent,
        SavePushSubscriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Endpoint) ||
            string.IsNullOrWhiteSpace(request.P256dh) ||
            string.IsNullOrWhiteSpace(request.Auth))
        {
            return ApplicationResult<bool>.ValidationError("Subscription không hợp lệ.");
        }

        var now = DateTime.UtcNow;
        var endpoint = request.Endpoint.Trim();
        var subscription = await pushSubscriptionRepository.GetByEndpointAsync(
            endpoint, cancellationToken);
        var created = subscription is null;

        if (subscription is null)
        {
            subscription = new PushSubscription
            {
                UserId = userId,
                Endpoint = endpoint,
                P256dh = request.P256dh.Trim(),
                Auth = request.Auth.Trim(),
                ExpirationTime = request.ExpirationTime,
                UserAgent = userAgent,
                CreatedAt = now,
                UpdatedAt = now
            };
            await pushSubscriptionRepository.AddAsync(subscription, cancellationToken);
        }
        else
        {
            subscription.UserId = userId;
            subscription.P256dh = request.P256dh.Trim();
            subscription.Auth = request.Auth.Trim();
            subscription.ExpirationTime = request.ExpirationTime;
            subscription.UserAgent = userAgent;
            subscription.UpdatedAt = now;
            await pushSubscriptionRepository.SaveChangesAsync(cancellationToken);
        }

        return ApplicationResult<bool>.Success(created);
    }

    public async Task<ApplicationResult<bool>> DeleteAsync(
        int userId,
        DeletePushSubscriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        var endpoint = request.Endpoint?.Trim();
        if (string.IsNullOrWhiteSpace(endpoint))
        {
            return ApplicationResult<bool>.ValidationError("Subscription không hợp lệ.");
        }

        var subscription = await pushSubscriptionRepository.GetByEndpointAndUserAsync(
            endpoint, userId, cancellationToken);
        if (subscription is not null)
        {
            await pushSubscriptionRepository.DeleteAsync(subscription, cancellationToken);
        }

        return ApplicationResult<bool>.Success(subscription is not null);
    }

    public async Task<ApplicationResult<WebPushDeliveryResult>> SendTestAsync(
        int userId,
        TestPushNotificationRequest? request,
        CancellationToken cancellationToken = default)
    {
        var title = string.IsNullOrWhiteSpace(request?.Title)
            ? DefaultTestTitle
            : request.Title.Trim();
        var body = string.IsNullOrWhiteSpace(request?.Body)
            ? DefaultTestBody
            : request.Body.Trim();
        var url = string.IsNullOrWhiteSpace(request?.Url)
            ? DefaultTestUrl
            : request.Url.Trim();

        if (!url.StartsWith('/') || url.StartsWith("//", StringComparison.Ordinal))
        {
            return ApplicationResult<WebPushDeliveryResult>.ValidationError(
                "URL thông báo phải là đường dẫn nội bộ bắt đầu bằng '/'.");
        }

        var result = await webPushService.SendTestNotificationAsync(userId, title, body, url);
        return ApplicationResult<WebPushDeliveryResult>.Success(result);
    }
}
