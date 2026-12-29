using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/push-subscriptions")]
public class PushSubscriptionsController(
    IPushSubscriptionService pushSubscriptionService,
    ILogger<PushSubscriptionsController> logger) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Save(
        [FromBody] SavePushSubscriptionRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await pushSubscriptionService.SaveAsync(
            userId.Value,
            Request.Headers.UserAgent.ToString(),
            request,
            cancellationToken);
        if (result.Status == ApplicationResultStatus.ValidationError)
        {
            return BadRequest(result.ErrorMessage);
        }

        logger.LogInformation(
            result.Value
                ? "Registered new push subscription UserId={UserId} Endpoint={Endpoint}"
                : "Updated existing push subscription UserId={UserId} Endpoint={Endpoint}",
            userId.Value,
            request.Endpoint.Trim());
        return NoContent();
    }

    [HttpPost("unsubscribe")]
    public async Task<IActionResult> Delete(
        [FromBody] DeletePushSubscriptionRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await pushSubscriptionService.DeleteAsync(
            userId.Value,
            request,
            cancellationToken);
        if (result.Status == ApplicationResultStatus.ValidationError)
        {
            return BadRequest(result.ErrorMessage);
        }

        logger.LogInformation(
            result.Value
                ? "Removed push subscription UserId={UserId} Endpoint={Endpoint}"
                : "Push subscription already removed UserId={UserId} Endpoint={Endpoint}",
            userId.Value,
            request.Endpoint.Trim());
        return NoContent();
    }

    [HttpPost("test")]
    public async Task<ActionResult<WebPushDeliveryResult>> Test(
        [FromBody] TestPushNotificationRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await pushSubscriptionService.SendTestAsync(
            userId.Value,
            request,
            cancellationToken);
        return result.Status == ApplicationResultStatus.ValidationError
            ? BadRequest(result.ErrorMessage)
            : Ok(result.Value);
    }

    private int? GetCurrentUserId()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier) ??
                          User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return int.TryParse(userIdValue, out var userId) ? userId : null;
    }
}
