using System.ComponentModel.DataAnnotations;

namespace FlowerShop.Application.Dtos;

public record SavePushSubscriptionRequest(
    [param: Required] string Endpoint,
    [param: Required] string P256dh,
    [param: Required] string Auth,
    long? ExpirationTime);

public record DeletePushSubscriptionRequest(
    [param: Required] string Endpoint);

public record TestPushNotificationRequest(
    [param: MaxLength(100)] string? Title,
    [param: MaxLength(300)] string? Body,
    [param: MaxLength(500)] string? Url);
