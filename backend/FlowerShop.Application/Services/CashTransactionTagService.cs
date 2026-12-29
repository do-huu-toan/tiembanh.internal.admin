using System.Text.RegularExpressions;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Services;

public static class CashTransactionTagRules
{
    public static string? NormalizeType(string? value)
    {
        var type = value?.Trim().ToUpperInvariant();
        return type is "INCOME" or "EXPENSE" ? type : null;
    }

    public static string NameKey(string name) => name.Trim().ToLowerInvariant();
    public static string? NormalizeColor(string? color) =>
        color is not null && Regex.IsMatch(color, "^#[0-9a-fA-F]{6}$")
            ? color.ToUpperInvariant() : null;
}

public sealed class CashTransactionTagService(ICashTransactionTagRepository repository) : ICashTransactionTagService
{
    public async Task<IReadOnlyList<CashTransactionTagResponse>> GetAllAsync(
        string? type, CancellationToken cancellationToken = default)
    {
        var normalizedType = CashTransactionTagRules.NormalizeType(type);
        if (!string.IsNullOrWhiteSpace(type) && normalizedType is null)
            return [];
        var tags = await repository.GetAllAsync(normalizedType, cancellationToken);
        return tags.Select(Map).ToList();
    }

    public async Task<ApplicationResult<CashTransactionTagResponse>> CreateAsync(
        CashTransactionTagCreateRequest request, CancellationToken cancellationToken = default)
    {
        var type = CashTransactionTagRules.NormalizeType(request.Type);
        if (type is null)
            return ApplicationResult<CashTransactionTagResponse>.ValidationError("Loại giao dịch không hợp lệ.");
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120)
            return ApplicationResult<CashTransactionTagResponse>.ValidationError("Tên tag phải có từ 1 đến 120 ký tự.");
        var color = CashTransactionTagRules.NormalizeColor(request.Color);
        if (color is null)
            return ApplicationResult<CashTransactionTagResponse>.ValidationError("Màu tag phải có dạng #RRGGBB.");

        var tag = new CashTransactionTag
        {
            Type = type, Name = name, NameKey = CashTransactionTagRules.NameKey(name),
            Color = color, CreatedAt = DateTime.UtcNow
        };
        if (!await repository.TryAddAsync(tag, cancellationToken))
            return ApplicationResult<CashTransactionTagResponse>.ValidationError("Tag này đã tồn tại trong loại giao dịch đã chọn.");
        return ApplicationResult<CashTransactionTagResponse>.Success(Map(tag));
    }

    public async Task<ApplicationResult<CashTransactionTagResponse>> UpdateColorAsync(
        int id, CashTransactionTagColorRequest request, CancellationToken cancellationToken = default)
    {
        var color = CashTransactionTagRules.NormalizeColor(request.Color);
        if (color is null)
            return ApplicationResult<CashTransactionTagResponse>.ValidationError("Màu tag phải có dạng #RRGGBB.");
        var tag = await repository.GetByIdAsync(id, cancellationToken);
        if (tag is null || tag.IsDeleted)
            return ApplicationResult<CashTransactionTagResponse>.NotFound();
        tag.Color = color;
        await repository.SaveChangesAsync(cancellationToken);
        return ApplicationResult<CashTransactionTagResponse>.Success(Map(tag));
    }

    public async Task<ApplicationResult<CashTransactionTagResponse>> UpdateAsync(
        int id, CashTransactionTagUpdateRequest request, CancellationToken cancellationToken = default)
    {
        var tag = await repository.GetByIdAsync(id, cancellationToken);
        if (tag is null || tag.IsDeleted)
            return ApplicationResult<CashTransactionTagResponse>.NotFound();
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120)
            return ApplicationResult<CashTransactionTagResponse>.ValidationError("Tên tag phải có từ 1 đến 120 ký tự.");
        var color = CashTransactionTagRules.NormalizeColor(request.Color);
        if (color is null)
            return ApplicationResult<CashTransactionTagResponse>.ValidationError("Màu tag phải có dạng #RRGGBB.");
        if (!await repository.TryUpdateAsync(tag, name, CashTransactionTagRules.NameKey(name), color, cancellationToken))
            return ApplicationResult<CashTransactionTagResponse>.ValidationError("Tag này đã tồn tại trong loại giao dịch đã chọn.");
        return ApplicationResult<CashTransactionTagResponse>.Success(Map(tag));
    }

    public async Task<ApplicationResult<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var tag = await repository.GetByIdAsync(id, cancellationToken);
        if (tag is null || tag.IsDeleted)
            return ApplicationResult<bool>.NotFound();
        if (!await repository.TryDeleteAsync(tag, cancellationToken))
            return ApplicationResult<bool>.ValidationError("Không thể xóa tag do ràng buộc dữ liệu. Vui lòng kiểm tra lại cấu trúc database.");
        return ApplicationResult<bool>.Success(true);
    }

    private static CashTransactionTagResponse Map(CashTransactionTag tag) =>
        new(tag.Id, tag.Type, tag.Name, tag.Color);
}
