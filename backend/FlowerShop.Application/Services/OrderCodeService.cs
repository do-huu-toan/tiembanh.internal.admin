using FlowerShop.Application.Common;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Repositories;

namespace FlowerShop.Application.Services;

public sealed class OrderCodeService(IOrderRepository orderRepository) : IOrderCodeService
{
    public async Task<string> GenerateAsync(CancellationToken cancellationToken = default)
    {
        var todayPrefix = $"DH{BusinessTime.GetVietnamToday():yyyyMMdd}";
        var latestOrderCode = await orderRepository.GetLatestOrderCodeAsync(
            todayPrefix, cancellationToken);

        var nextSequence = 1;
        if (!string.IsNullOrWhiteSpace(latestOrderCode) &&
            latestOrderCode.Length >= todayPrefix.Length + 4 &&
            int.TryParse(latestOrderCode[^4..], out var latestSequence))
        {
            nextSequence = latestSequence + 1;
        }

        return $"{todayPrefix}{nextSequence:D4}";
    }
}
