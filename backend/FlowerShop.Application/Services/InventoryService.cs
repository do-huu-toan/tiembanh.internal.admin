using System.Globalization;
using System.Text;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Services;

public sealed class InventoryService(
    IInventoryRepository repository,
    IInventoryTransactionRunner transactions) : IInventoryService
{
    public async Task<IReadOnlyList<MaterialResponse>> GetMaterialsAsync(
        string? keyword,
        bool includeInactive,
        CancellationToken cancellationToken = default) =>
        (await repository.GetMaterialsAsync(keyword, includeInactive, cancellationToken))
        .Select(MapMaterial)
        .ToList();

    public async Task<ApplicationResult<MaterialResponse>> CreateMaterialAsync(
        MaterialUpsertRequest request,
        CancellationToken cancellationToken = default)
    {
        var error = ValidateMaterial(request, requireCode: false);
        if (error is not null) return ApplicationResult<MaterialResponse>.ValidationError(error);
        var code = string.IsNullOrWhiteSpace(request.Code)
            ? await GenerateUniqueCodeAsync(request.Name, cancellationToken)
            : request.Code.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(request.Code) &&
            await repository.MaterialCodeExistsAsync(code, null, cancellationToken))
            return ApplicationResult<MaterialResponse>.ValidationError("Mã nguyên liệu đã tồn tại.");

        var material = new Material
        {
            Code = code,
            Name = request.Name.Trim(),
            Category = request.Category?.Trim(),
            Unit = request.Unit.Trim(),
            MinStock = request.MinStock,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        repository.AddMaterial(material);
        try { await repository.SaveChangesAsync(cancellationToken); }
        catch (InventoryValidationException exception)
        {
            return ApplicationResult<MaterialResponse>.ValidationError(exception.Message);
        }
        return ApplicationResult<MaterialResponse>.Success(MapMaterial(material));
    }

    public async Task<ApplicationResult<MaterialResponse>> UpdateMaterialAsync(
        int id,
        MaterialUpsertRequest request,
        CancellationToken cancellationToken = default)
    {
        var error = ValidateMaterial(request, requireCode: false);
        if (error is not null) return ApplicationResult<MaterialResponse>.ValidationError(error);
        var material = await repository.GetMaterialAsync(id, cancellationToken);
        if (material is null) return ApplicationResult<MaterialResponse>.NotFound();
        var code = string.IsNullOrWhiteSpace(request.Code)
            ? material.Code
            : request.Code.Trim().ToUpperInvariant();
        if (await repository.MaterialCodeExistsAsync(code, id, cancellationToken))
            return ApplicationResult<MaterialResponse>.ValidationError("Mã nguyên liệu đã tồn tại.");
        if (!string.Equals(material.Unit, request.Unit.Trim(), StringComparison.OrdinalIgnoreCase) &&
            await repository.HasMaterialHistoryAsync(id, cancellationToken))
            return ApplicationResult<MaterialResponse>.ValidationError("Không thể đổi đơn vị của nguyên liệu đã có lịch sử.");

        material.Code = code;
        material.Name = request.Name.Trim();
        material.Category = request.Category?.Trim();
        material.Unit = request.Unit.Trim();
        material.MinStock = request.MinStock;
        material.IsActive = request.IsActive;
        material.UpdatedAt = DateTime.UtcNow;
        try { await repository.SaveChangesAsync(cancellationToken); }
        catch (InventoryValidationException exception)
        {
            return ApplicationResult<MaterialResponse>.ValidationError(exception.Message);
        }
        return ApplicationResult<MaterialResponse>.Success(MapMaterial(material));
    }

    public async Task<ApplicationResult<IReadOnlyList<MaterialReservationResponse>>> GetReservationsAsync(
        int materialId,
        CancellationToken cancellationToken = default)
    {
        if (await repository.GetMaterialAsync(materialId, cancellationToken) is null)
            return ApplicationResult<IReadOnlyList<MaterialReservationResponse>>.NotFound();
        var rows = await repository.GetMaterialReservationsAsync(materialId, cancellationToken);
        return ApplicationResult<IReadOnlyList<MaterialReservationResponse>>.Success(rows.Select(x =>
            new MaterialReservationResponse(x.OrderId, x.Order?.OrderCode ?? string.Empty,
                x.Order?.DeliveryTime, x.Quantity)).ToList());
    }

    public async Task<ApplicationResult<IReadOnlyList<ProductMaterialResponse>>> GetRecipeAsync(
        int productId,
        CancellationToken cancellationToken = default)
    {
        if (!await repository.ProductExistsAsync(productId, cancellationToken))
            return ApplicationResult<IReadOnlyList<ProductMaterialResponse>>.NotFound();
        var lines = await repository.GetRecipeAsync(productId, cancellationToken);
        return ApplicationResult<IReadOnlyList<ProductMaterialResponse>>.Success(lines.Select(MapRecipe).ToList());
    }

    public async Task<ApplicationResult<IReadOnlyList<ProductMaterialResponse>>> SetRecipeAsync(
        int productId,
        IReadOnlyList<ProductMaterialRequest> request,
        CancellationToken cancellationToken = default)
    {
        if (!await repository.ProductExistsAsync(productId, cancellationToken))
            return ApplicationResult<IReadOnlyList<ProductMaterialResponse>>.NotFound();
        if (request.Any(x => x.MaterialId <= 0 || !ValidQuantity(x.Quantity)) ||
            request.Select(x => x.MaterialId).Distinct().Count() != request.Count)
            return ApplicationResult<IReadOnlyList<ProductMaterialResponse>>.ValidationError("Định mức nguyên liệu không hợp lệ.");

        foreach (var line in request)
        {
            var material = await repository.GetMaterialAsync(line.MaterialId, cancellationToken);
            if (material is null || !material.IsActive)
                return ApplicationResult<IReadOnlyList<ProductMaterialResponse>>.ValidationError("Định mức chứa nguyên liệu không hoạt động.");
        }

        await transactions.ExecuteAsync(async () =>
        {
            await repository.ReplaceRecipeAsync(
                productId,
                request.Select(x => new ProductMaterial
                {
                    ProductId = productId,
                    MaterialId = x.MaterialId,
                    Quantity = x.Quantity
                }).ToList(),
                cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);
            return true;
        }, cancellationToken);

        var lines = await repository.GetRecipeAsync(productId, cancellationToken);
        return ApplicationResult<IReadOnlyList<ProductMaterialResponse>>.Success(lines.Select(MapRecipe).ToList());
    }

    public async Task<IReadOnlyList<InventoryDocumentResponse>> GetDocumentsAsync(
        int? materialId,
        DateTime? from,
        DateTime? to,
        CancellationToken cancellationToken = default) =>
        (await repository.GetDocumentsAsync(materialId, from, to, cancellationToken))
        .Select(MapDocument)
        .ToList();

    public async Task<ApplicationResult<InventoryDocumentResponse>> PostReceiptAsync(
        InventoryReceiptRequest request,
        string actor,
        CancellationToken cancellationToken = default)
    {
        if (request.RequestId == Guid.Empty)
            return ApplicationResult<InventoryDocumentResponse>.ValidationError("Thiếu mã yêu cầu nhập kho.");
        var sourceKey = $"receipt:{request.RequestId:N}";
        var previous = await repository.GetDocumentBySourceKeyAsync(sourceKey, cancellationToken);
        if (previous is not null)
            return ApplicationResult<InventoryDocumentResponse>.Success(MapDocument(previous));
        if (request.Lines is not { Count: > 0 })
            return ApplicationResult<InventoryDocumentResponse>.ValidationError("Phiếu nhập cần ít nhất một nguyên liệu.");
        var lines = new List<InventoryDocumentLine>();
        foreach (var item in request.Lines)
        {
            var material = await repository.GetMaterialReadOnlyAsync(item.MaterialId, cancellationToken);
            if (material is null || !material.IsActive)
                return ApplicationResult<InventoryDocumentResponse>.ValidationError("Nguyên liệu nhập kho không hợp lệ.");
            if (!ValidQuantity(item.InputQuantity) || !ValidQuantity(item.ConversionFactor) ||
                string.IsNullOrWhiteSpace(item.InputUnit))
                return ApplicationResult<InventoryDocumentResponse>.ValidationError("Số lượng hoặc đơn vị nhập không hợp lệ.");
            var quantity = item.InputQuantity * item.ConversionFactor;
            if (!ValidQuantity(quantity))
                return ApplicationResult<InventoryDocumentResponse>.ValidationError("Số lượng sau quy đổi phải có tối đa 3 chữ số thập phân.");
            lines.Add(new InventoryDocumentLine
            {
                MaterialId = item.MaterialId,
                QuantityDelta = quantity,
                InputQuantity = item.InputQuantity,
                InputUnit = item.InputUnit.Trim(),
                ConversionFactor = item.ConversionFactor
            });
        }

        var document = new InventoryDocument
        {
            Type = "RECEIPT",
            SourceKey = sourceKey,
            Note = request.Note?.Trim(),
            OccurredAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = actor,
            Lines = lines
        };
        try
        {
            await transactions.ExecuteAsync(async () =>
            {
                var error = await repository.PostDocumentAsync(document, cancellationToken);
                if (error is not null) throw new InventoryValidationException(error);
                await repository.SaveChangesAsync(cancellationToken);
                return true;
            }, cancellationToken);
        }
        catch (InventoryValidationException exception)
        {
            return ApplicationResult<InventoryDocumentResponse>.ValidationError(exception.Message);
        }
        catch (InventoryDuplicateDocumentException)
        {
            var duplicate = await repository.GetDocumentBySourceKeyAsync(sourceKey, cancellationToken);
            return ApplicationResult<InventoryDocumentResponse>.Success(MapDocument(duplicate!));
        }
        var saved = await repository.GetDocumentAsync(document.Id, cancellationToken);
        return ApplicationResult<InventoryDocumentResponse>.Success(MapDocument(saved!));
    }

    public async Task<ApplicationResult<InventoryDocumentResponse>> PostCountAsync(
        InventoryCountRequest request,
        string actor,
        CancellationToken cancellationToken = default)
    {
        if (request.RequestId == Guid.Empty)
            return ApplicationResult<InventoryDocumentResponse>.ValidationError("Thiếu mã yêu cầu kiểm kê.");
        var sourceKey = $"count:{request.RequestId:N}";
        var previous = await repository.GetDocumentBySourceKeyAsync(sourceKey, cancellationToken);
        if (previous is not null)
            return ApplicationResult<InventoryDocumentResponse>.Success(MapDocument(previous));
        if (request.CountedQuantity < 0 || decimal.Round(request.CountedQuantity, 3) != request.CountedQuantity)
            return ApplicationResult<InventoryDocumentResponse>.ValidationError("Số lượng kiểm kê không hợp lệ.");
        if (string.IsNullOrWhiteSpace(request.Reason))
            return ApplicationResult<InventoryDocumentResponse>.ValidationError("Cần nhập lý do kiểm kê.");
        if (await repository.GetMaterialReadOnlyAsync(request.MaterialId, cancellationToken) is null)
            return ApplicationResult<InventoryDocumentResponse>.NotFound();

        int documentId;
        try
        {
            documentId = await transactions.ExecuteAsync(async () =>
            {
                var document = await repository.PostCountAsync(
                    request.MaterialId,
                    request.CountedQuantity,
                    request.Reason.Trim(),
                    actor,
                    cancellationToken);
                document.SourceKey = sourceKey;
                await repository.SaveChangesAsync(cancellationToken);
                return document.Id;
            }, cancellationToken);
        }
        catch (InventoryDuplicateDocumentException)
        {
            var duplicate = await repository.GetDocumentBySourceKeyAsync(sourceKey, cancellationToken);
            return ApplicationResult<InventoryDocumentResponse>.Success(MapDocument(duplicate!));
        }
        var saved = await repository.GetDocumentAsync(documentId, cancellationToken);
        return ApplicationResult<InventoryDocumentResponse>.Success(MapDocument(saved!));
    }

    public async Task<ApplicationResult<InventoryDocumentResponse>> PostReturnAsync(
        InventoryReturnRequest request,
        string actor,
        CancellationToken cancellationToken = default)
    {
        if (request.RequestId == Guid.Empty)
            return ApplicationResult<InventoryDocumentResponse>.ValidationError("Thiếu mã yêu cầu trả kho.");
        var sourceKey = $"return:{request.RequestId:N}";
        var previous = await repository.GetDocumentBySourceKeyAsync(sourceKey, cancellationToken);
        if (previous is not null)
            return ApplicationResult<InventoryDocumentResponse>.Success(MapDocument(previous));
        if (string.IsNullOrWhiteSpace(request.OrderCode) || request.OrderCode.Trim().Length > 50)
            return ApplicationResult<InventoryDocumentResponse>.ValidationError("Cần mã đơn hàng trả nguyên liệu.");
        if (string.IsNullOrWhiteSpace(request.Reason))
            return ApplicationResult<InventoryDocumentResponse>.ValidationError("Cần lý do trả nguyên liệu.");
        if (request.Lines is not { Count: > 0 } || request.Lines.Any(x => x.MaterialId <= 0 || !ValidQuantity(x.Quantity)))
            return ApplicationResult<InventoryDocumentResponse>.ValidationError("Danh sách nguyên liệu trả lại không hợp lệ.");
        foreach (var line in request.Lines)
        {
            if (await repository.GetMaterialReadOnlyAsync(line.MaterialId, cancellationToken) is null)
                return ApplicationResult<InventoryDocumentResponse>.ValidationError("Nguyên liệu trả lại không tồn tại.");
        }

        var document = new InventoryDocument
        {
            Type = "RETURN",
            SourceKey = sourceKey,
            OrderCodeSnapshot = request.OrderCode.Trim(),
            Note = request.Reason.Trim(),
            OccurredAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = actor,
            Lines = request.Lines.Select(x => new InventoryDocumentLine
            {
                MaterialId = x.MaterialId,
                QuantityDelta = x.Quantity
            }).ToList()
        };
        try
        {
            await transactions.ExecuteAsync(async () =>
            {
                var error = await repository.PostOrderReturnAsync(document, cancellationToken);
                if (error is not null) throw new InventoryValidationException(error);
                await repository.SaveChangesAsync(cancellationToken);
                return true;
            }, cancellationToken);
        }
        catch (InventoryValidationException exception)
        {
            return ApplicationResult<InventoryDocumentResponse>.ValidationError(exception.Message);
        }
        catch (InventoryDuplicateDocumentException)
        {
            var duplicate = await repository.GetDocumentBySourceKeyAsync(sourceKey, cancellationToken);
            return ApplicationResult<InventoryDocumentResponse>.Success(MapDocument(duplicate!));
        }
        var saved = await repository.GetDocumentAsync(document.Id, cancellationToken);
        return ApplicationResult<InventoryDocumentResponse>.Success(MapDocument(saved!));
    }

    private async Task<string> GenerateUniqueCodeAsync(string name, CancellationToken cancellationToken)
    {
        var baseCode = NormalizeCodeBase(name);
        var candidate = baseCode;
        var suffix = 2;
        while (await repository.MaterialCodeExistsAsync(candidate, null, cancellationToken))
        {
            var suffixText = $"-{suffix++}";
            var maxBaseLength = Math.Max(1, 64 - suffixText.Length);
            var trimmedBase = baseCode.Length > maxBaseLength ? baseCode[..maxBaseLength].TrimEnd('-') : baseCode;
            candidate = $"{(string.IsNullOrEmpty(trimmedBase) ? "NL" : trimmedBase)}{suffixText}";
        }
        return candidate;
    }

    private static string NormalizeCodeBase(string name)
    {
        var decomposed = name.Trim().Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder();
        var lastWasDash = false;
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
                continue;
            if (char.IsLetterOrDigit(ch))
            {
                builder.Append(char.ToUpperInvariant(ch));
                lastWasDash = false;
            }
            else if (!lastWasDash && builder.Length > 0)
            {
                builder.Append('-');
                lastWasDash = true;
            }
            if (builder.Length >= 56) break;
        }
        var result = builder.ToString().Trim('-');
        return string.IsNullOrEmpty(result) ? "NL" : result;
    }

    private static string? ValidateMaterial(MaterialUpsertRequest request, bool requireCode = true)
    {
        var trimmedCode = request.Code?.Trim();
        if (requireCode && string.IsNullOrWhiteSpace(trimmedCode))
            return "Mã nguyên liệu chỉ gồm chữ, số và dấu gạch ngang (tối đa 64 ký tự).";
        if (!string.IsNullOrWhiteSpace(trimmedCode) &&
            (trimmedCode.Length > 64 || trimmedCode.Any(x => !char.IsLetterOrDigit(x) && x != '-')))
            return "Mã nguyên liệu chỉ gồm chữ, số và dấu gạch ngang (tối đa 64 ký tự).";
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 160)
            return "Tên nguyên liệu phải có 1-160 ký tự.";
        if (string.IsNullOrWhiteSpace(request.Unit) || request.Unit.Trim().Length > 30)
            return "Đơn vị nguyên liệu phải có 1-30 ký tự.";
        if (request.Category?.Trim().Length > 80)
            return "Nhóm nguyên liệu tối đa 80 ký tự.";
        if (request.MinStock < 0 || decimal.Round(request.MinStock, 3) != request.MinStock)
            return "Ngưỡng cảnh báo không hợp lệ.";
        return null;
    }

    private static bool ValidQuantity(decimal value) => value > 0 && decimal.Round(value, 3) == value;

    private static MaterialResponse MapMaterial(Material material)
    {
        var onHand = material.Balance?.OnHand ?? 0;
        var reserved = material.Balance?.Reserved ?? 0;
        return new MaterialResponse(
            material.Id,
            material.Code,
            material.Name,
            material.Category,
            material.Unit,
            material.MinStock,
            material.IsActive,
            onHand,
            reserved,
            onHand - reserved);
    }

    private static ProductMaterialResponse MapRecipe(ProductMaterial line) =>
        new(line.MaterialId, line.Material?.Name ?? string.Empty, line.Material?.Unit ?? string.Empty, line.Quantity);

    private static InventoryDocumentResponse MapDocument(InventoryDocument document) =>
        new(
            document.Id,
            document.Type,
            document.OrderCodeSnapshot,
            document.Note,
            document.OccurredAt,
            document.CreatedBy,
            document.Lines.Select(x => new InventoryDocumentLineResponse(
                x.MaterialId,
                x.Material?.Name ?? string.Empty,
                x.Material?.Unit ?? string.Empty,
                x.QuantityDelta,
                x.InputQuantity,
                x.InputUnit,
                x.ConversionFactor)).ToList());
}
