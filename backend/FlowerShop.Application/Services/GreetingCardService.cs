using System.Security.Cryptography;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Services;

public sealed class GreetingCardService(IGreetingCardRepository repository, IImageProcessingService imageProcessingService) : IGreetingCardService
{
    private const int DefaultPage = 1;
    private const int MaxPageSize = 100;
    private static readonly HashSet<string> ThemeKeys = ["botanical", "rose", "sage", "lavender"];

    public async Task<PagedResponse<GreetingCardResponse>> GetPageAsync(
        string? keyword,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(DefaultPage, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var result = await repository.GetPageAsync(keyword, status, page, pageSize, cancellationToken);
        return new PagedResponse<GreetingCardResponse>(result.Items.Select(Map).ToArray(), result.Total, page, pageSize);
    }

    public async Task<ApplicationResult<GreetingCardResponse>> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var card = await repository.GetByIdAsync(id, cancellationToken);
        return card is null
            ? ApplicationResult<GreetingCardResponse>.NotFound()
            : ApplicationResult<GreetingCardResponse>.Success(Map(card));
    }

    public async Task<ApplicationResult<GreetingCardResponse>> CreateAsync(
        GreetingCardUpsertRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = await ValidateAsync(request, cancellationToken);
        if (validation is not null)
        {
            return ApplicationResult<GreetingCardResponse>.ValidationError(validation);
        }

        var now = DateTime.UtcNow;
        var card = new GreetingCard
        {
            OrderId = request.OrderId,
            SenderName = request.SenderName.Trim(),
            RecipientName = request.RecipientName.Trim(),
            Message = request.Message.Trim(),
            ThemeKey = request.ThemeKey.Trim().ToLowerInvariant(),
            MusicUrl = NormalizeMusicUrl(request.MusicUrl),
            ExpiresAtUtc = NormalizeUtc(request.ExpiresAtUtc),
            Status = "Draft",
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        await repository.AddAsync(card, cancellationToken);
        return ApplicationResult<GreetingCardResponse>.Success(Map(card));
    }

    public async Task<ApplicationResult<GreetingCardResponse>> UpdateAsync(
        int id,
        GreetingCardUpsertRequest request,
        CancellationToken cancellationToken = default)
    {
        var card = await repository.GetByIdAsync(id, cancellationToken);
        if (card is null)
        {
            return ApplicationResult<GreetingCardResponse>.NotFound();
        }

        var validation = await ValidateAsync(request, cancellationToken);
        if (validation is not null)
        {
            return ApplicationResult<GreetingCardResponse>.ValidationError(validation);
        }

        card.OrderId = request.OrderId;
        card.SenderName = request.SenderName.Trim();
        card.RecipientName = request.RecipientName.Trim();
        card.Message = request.Message.Trim();
        card.ThemeKey = request.ThemeKey.Trim().ToLowerInvariant();
        card.MusicUrl = NormalizeMusicUrl(request.MusicUrl);
        card.ExpiresAtUtc = NormalizeUtc(request.ExpiresAtUtc);
        card.UpdatedAtUtc = DateTime.UtcNow;
        await repository.SaveChangesAsync(cancellationToken);
        return ApplicationResult<GreetingCardResponse>.Success(Map(card));
    }

    public async Task<ApplicationResult<GreetingCardResponse>> SetActiveAsync(
        int id,
        bool active,
        CancellationToken cancellationToken = default)
    {
        var card = await repository.GetByIdAsync(id, cancellationToken);
        if (card is null)
        {
            return ApplicationResult<GreetingCardResponse>.NotFound();
        }

        if (active)
        {
            if (card.ExpiresAtUtc.HasValue && card.ExpiresAtUtc.Value <= DateTime.UtcNow)
            {
                return ApplicationResult<GreetingCardResponse>.ValidationError("Thiệp đã hết hạn, vui lòng cập nhật thời hạn trước khi kích hoạt.");
            }

            if (card.Status == "Revoked" || string.IsNullOrWhiteSpace(card.PublicToken))
            {
                card.PublicToken = CreateToken();
            }

            card.Status = "Active";
        }
        else
        {
            card.Status = "Revoked";
        }

        card.UpdatedAtUtc = DateTime.UtcNow;
        await repository.SaveChangesAsync(cancellationToken);
        return ApplicationResult<GreetingCardResponse>.Success(Map(card));
    }

    public async Task<ApplicationResult<GreetingCardResponse>> UploadImageAsync(
        int id,
        UploadedFile file,
        CancellationToken cancellationToken = default)
    {
        var card = await repository.GetByIdAsync(id, cancellationToken);
        if (card is null)
        {
            return ApplicationResult<GreetingCardResponse>.NotFound();
        }

        if (file.Length <= 0 || file.Length > 10 * 1024 * 1024)
        {
            return ApplicationResult<GreetingCardResponse>.ValidationError("Ảnh thiệp phải có dung lượng từ 1 byte đến 10 MB.");
        }

        ProcessedImageResult processed;
        try
        {
            processed = await imageProcessingService.ProcessUploadAsync(file, "greeting-cards", cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return ApplicationResult<GreetingCardResponse>.ValidationError("Tệp tải lên không phải ảnh hợp lệ hoặc không thể xử lý.");
        }

        var oldImageUrl = card.ImageUrl;
        var oldThumbnailUrl = card.ImageThumbnailUrl;
        card.ImageUrl = processed.ImageUrl;
        card.ImageThumbnailUrl = processed.ThumbnailUrl;
        card.UpdatedAtUtc = DateTime.UtcNow;
        await repository.SaveChangesAsync(cancellationToken);
        await imageProcessingService.DeleteImagesAsync(oldImageUrl, oldThumbnailUrl, cancellationToken);
        return ApplicationResult<GreetingCardResponse>.Success(Map(card));
    }

    public async Task<ApplicationResult<GreetingCardResponse>> RemoveImageAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var card = await repository.GetByIdAsync(id, cancellationToken);
        if (card is null)
        {
            return ApplicationResult<GreetingCardResponse>.NotFound();
        }

        var imageUrl = card.ImageUrl;
        var thumbnailUrl = card.ImageThumbnailUrl;
        card.ImageUrl = null;
        card.ImageThumbnailUrl = null;
        card.UpdatedAtUtc = DateTime.UtcNow;
        await repository.SaveChangesAsync(cancellationToken);
        await imageProcessingService.DeleteImagesAsync(imageUrl, thumbnailUrl, cancellationToken);
        return ApplicationResult<GreetingCardResponse>.Success(Map(card));
    }

    public async Task<ApplicationResult<PublicGreetingCardResponse>> GetPublicAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        var card = await repository.GetActiveByTokenAsync(token, DateTime.UtcNow, cancellationToken);
        if (card is null)
        {
            return ApplicationResult<PublicGreetingCardResponse>.NotFound();
        }

        var now = DateTime.UtcNow;
        card.OpenCount++;
        card.FirstOpenedAtUtc ??= now;
        card.LastOpenedAtUtc = now;
        await repository.SaveChangesAsync(cancellationToken);

        return ApplicationResult<PublicGreetingCardResponse>.Success(new PublicGreetingCardResponse(
            card.SenderName,
            card.RecipientName,
            card.Message,
            card.ThemeKey,
            card.MusicUrl,
            card.ImageUrl));
    }

    private async Task<string?> ValidateAsync(
        GreetingCardUpsertRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.SenderName) || request.SenderName.Trim().Length > 120)
        {
            return "Tên người gửi là bắt buộc và tối đa 120 ký tự.";
        }

        if (string.IsNullOrWhiteSpace(request.RecipientName) || request.RecipientName.Trim().Length > 120)
        {
            return "Tên người nhận là bắt buộc và tối đa 120 ký tự.";
        }

        if (string.IsNullOrWhiteSpace(request.Message) || request.Message.Trim().Length > 2000)
        {
            return "Lời chúc là bắt buộc và tối đa 2.000 ký tự.";
        }

        if (string.IsNullOrWhiteSpace(request.ThemeKey) || !ThemeKeys.Contains(request.ThemeKey.Trim().ToLowerInvariant()))
        {
            return "Chủ đề thiệp không hợp lệ.";
        }

        if (!string.IsNullOrWhiteSpace(request.MusicUrl) && request.MusicUrl.Trim().Length > 1000)
        {
            return "Đường dẫn nhạc tối đa 1.000 ký tự.";
        }

        if (!string.IsNullOrWhiteSpace(request.MusicUrl) &&
            (!Uri.TryCreate(request.MusicUrl.Trim(), UriKind.Absolute, out var musicUri) || musicUri.Scheme != Uri.UriSchemeHttps))
        {
            return "Đường dẫn nhạc phải là URL HTTPS hợp lệ.";
        }

        if (request.ExpiresAtUtc.HasValue && NormalizeUtc(request.ExpiresAtUtc) <= DateTime.UtcNow)
        {
            return "Thời hạn thiệp phải nằm trong tương lai.";
        }

        if (request.OrderId.HasValue && !await repository.OrderExistsAsync(request.OrderId.Value, cancellationToken))
        {
            return "Đơn hàng liên kết không tồn tại.";
        }

        return null;
    }

    private static string CreateToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();

    private static DateTime? NormalizeUtc(DateTime? value) => value.HasValue
        ? value.Value.Kind == DateTimeKind.Utc ? value.Value : value.Value.ToUniversalTime()
        : null;

    private static string? NormalizeMusicUrl(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static GreetingCardResponse Map(GreetingCard card)
    {
        var status = card.Status == "Active" && card.ExpiresAtUtc.HasValue && card.ExpiresAtUtc <= DateTime.UtcNow
            ? "Expired"
            : card.Status;

        return new GreetingCardResponse(
            card.Id,
            card.PublicToken,
            card.OrderId,
            card.SenderName,
            card.RecipientName,
            card.Message,
            card.ThemeKey,
            card.MusicUrl,
            card.ImageUrl,
            card.ImageThumbnailUrl,
            status,
            card.ExpiresAtUtc,
            card.OpenCount,
            card.FirstOpenedAtUtc,
            card.LastOpenedAtUtc,
            card.CreatedAtUtc,
            card.UpdatedAtUtc);
    }
}




