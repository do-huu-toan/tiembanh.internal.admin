using FlowerShop.Application.Dtos;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;
using FlowerShop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FlowerShop.Infrastructure.Repositories;

public sealed class InventoryRepository(AppDbContext dbContext) : IInventoryRepository
{
    public async Task<IReadOnlyList<Material>> GetMaterialsAsync(
        string? keyword,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Materials.AsNoTracking().Include(x => x.Balance).AsQueryable();
        if (!includeInactive)
        {
            query = query.Where(x => x.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var value = keyword.Trim();
            query = query.Where(x =>
                EF.Functions.ILike(x.Name, $"%{value}%") ||
                EF.Functions.ILike(x.Code, $"%{value}%"));
        }

        return await query.OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync(cancellationToken);
    }

    public Task<Material?> GetMaterialAsync(int id, CancellationToken cancellationToken = default) =>
        dbContext.Materials.Include(x => x.Balance).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Material?> GetMaterialReadOnlyAsync(int id, CancellationToken cancellationToken = default) =>
        dbContext.Materials.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<bool> MaterialCodeExistsAsync(
        string code,
        int? exceptId,
        CancellationToken cancellationToken = default) =>
        dbContext.Materials.AnyAsync(x => x.Code == code && (!exceptId.HasValue || x.Id != exceptId.Value), cancellationToken);

    public async Task<bool> HasMaterialHistoryAsync(int materialId, CancellationToken cancellationToken = default) =>
        await dbContext.InventoryDocumentLines.AnyAsync(x => x.MaterialId == materialId, cancellationToken) ||
        await dbContext.OrderMaterials.AnyAsync(x => x.MaterialId == materialId, cancellationToken) ||
        await dbContext.ProductMaterials.AnyAsync(x => x.MaterialId == materialId, cancellationToken);

    public void AddMaterial(Material material)
    {
        dbContext.Materials.Add(material);
        material.Balance = new MaterialBalance
        {
            Material = material,
            OnHand = 0,
            Reserved = 0,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public Task<bool> ProductExistsAsync(int productId, CancellationToken cancellationToken = default) =>
        dbContext.Products.AnyAsync(x => x.Id == productId, cancellationToken);

    public async Task<IReadOnlyList<ProductMaterial>> GetRecipeAsync(
        int productId,
        CancellationToken cancellationToken = default) =>
        await dbContext.ProductMaterials.AsNoTracking()
            .Include(x => x.Material)
            .Where(x => x.ProductId == productId)
            .OrderBy(x => x.Material!.Name)
            .ToListAsync(cancellationToken);

    public async Task ReplaceRecipeAsync(
        int productId,
        IReadOnlyList<ProductMaterial> lines,
        CancellationToken cancellationToken = default)
    {
        var current = await dbContext.ProductMaterials
            .Where(x => x.ProductId == productId)
            .ToListAsync(cancellationToken);
        dbContext.ProductMaterials.RemoveRange(current);
        await dbContext.SaveChangesAsync(cancellationToken);
        dbContext.ProductMaterials.AddRange(lines);
    }

    public async Task<IReadOnlyList<InventoryDocument>> GetDocumentsAsync(
        int? materialId,
        DateTime? from,
        DateTime? to,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.InventoryDocuments.AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.Lines).ThenInclude(x => x.Material)
            .AsQueryable();
        if (materialId.HasValue)
        {
            query = query.Where(x => x.Lines.Any(line => line.MaterialId == materialId.Value));
        }
        if (from.HasValue) query = query.Where(x => x.OccurredAt >= from.Value);
        if (to.HasValue) query = query.Where(x => x.OccurredAt < to.Value);
        return await query.OrderByDescending(x => x.OccurredAt).ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<InventoryDocument?> GetDocumentAsync(int id, CancellationToken cancellationToken = default) =>
        dbContext.InventoryDocuments.AsNoTracking()
            .Include(x => x.Lines).ThenInclude(x => x.Material)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<InventoryDocument?> GetDocumentBySourceKeyAsync(
        string sourceKey,
        CancellationToken cancellationToken = default) =>
        dbContext.InventoryDocuments.AsNoTracking()
            .Include(x => x.Lines).ThenInclude(x => x.Material)
            .FirstOrDefaultAsync(x => x.SourceKey == sourceKey, cancellationToken);

    public async Task<IReadOnlyList<OrderMaterial>> GetOrderMaterialsAsync(
        int orderId,
        CancellationToken cancellationToken = default) =>
        await dbContext.OrderMaterials.AsNoTracking()
            .Include(x => x.Material)
            .Where(x => x.OrderId == orderId)
            .OrderBy(x => x.Material!.Name)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<OrderMaterial>> GetMaterialReservationsAsync(
        int materialId,
        CancellationToken cancellationToken = default) =>
        await dbContext.OrderMaterials.AsNoTracking()
            .Include(x => x.Order)
            .Where(x => x.MaterialId == materialId && x.IsReserved)
            .OrderBy(x => x.Order!.DeliveryTime)
            .ToListAsync(cancellationToken);

    public async Task<string?> SetReservationAsync(
        Order order,
        IReadOnlyList<OrderMaterialRequest> lines,
        CancellationToken cancellationToken = default)
    {
        if (lines.Any(x => x.MaterialId <= 0 || x.Quantity <= 0 || decimal.Round(x.Quantity, 3) != x.Quantity) ||
            lines.Select(x => x.MaterialId).Distinct().Count() != lines.Count)
        {
            return "Danh sách nguyên liệu của đơn không hợp lệ.";
        }

        var current = await dbContext.OrderMaterials
            .Where(x => x.OrderId == order.Id)
            .ToListAsync(cancellationToken);
        var requested = lines.ToDictionary(x => x.MaterialId, x => x.Quantity);
        var ids = current.Select(x => x.MaterialId).Concat(requested.Keys).Distinct().OrderBy(x => x).ToList();
        var now = DateTime.UtcNow;

        foreach (var id in ids)
        {
            var balance = await LockBalanceAsync(id, cancellationToken);
            if (balance is null)
            {
                return $"Nguyên liệu {id} không tồn tại.";
            }

            var existing = current.FirstOrDefault(x => x.MaterialId == id);
            var oldQuantity = existing is { IsReserved: true } ? existing.Quantity : 0m;
            var newQuantity = requested.GetValueOrDefault(id);
            var delta = newQuantity - oldQuantity;
            if (delta > 0)
            {
                var material = await dbContext.Materials.FirstAsync(x => x.Id == id, cancellationToken);
                if (!material.IsActive)
                {
                    return $"Nguyên liệu {material.Name} đã ngừng dùng.";
                }
                if (balance.OnHand - balance.Reserved < delta)
                {
                    return $"Không đủ {material.Name}: cần thêm {delta - (balance.OnHand - balance.Reserved)} {material.Unit}.";
                }
            }

            balance.Reserved += delta;
            balance.UpdatedAt = now;
            if (existing is not null)
            {
                if (newQuantity == 0)
                {
                    dbContext.OrderMaterials.Remove(existing);
                }
                else
                {
                    existing.Quantity = newQuantity;
                    existing.IsReserved = true;
                    existing.UpdatedAt = now;
                }
            }
            else if (newQuantity > 0)
            {
                dbContext.OrderMaterials.Add(new OrderMaterial
                {
                    OrderId = order.Id,
                    MaterialId = id,
                    Quantity = newQuantity,
                    IsReserved = true,
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }
        }
        return null;
    }

    public async Task ReleaseReservationAsync(Order order, CancellationToken cancellationToken = default)
    {
        var current = await dbContext.OrderMaterials
            .Where(x => x.OrderId == order.Id && x.IsReserved)
            .OrderBy(x => x.MaterialId)
            .ToListAsync(cancellationToken);
        foreach (var line in current)
        {
            var balance = await LockBalanceAsync(line.MaterialId, cancellationToken)
                ?? throw new InvalidOperationException("Thiếu số dư nguyên liệu.");
            balance.Reserved -= line.Quantity;
            balance.UpdatedAt = DateTime.UtcNow;
            line.IsReserved = false;
            line.UpdatedAt = DateTime.UtcNow;
        }
    }

    public async Task<string?> CompleteOrderAsync(
        Order order,
        IReadOnlyList<OrderMaterialRequest>? actualLines,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var sourceKey = $"order:{order.Id}:issue";
        if (await dbContext.InventoryDocuments.AnyAsync(x => x.SourceKey == sourceKey, cancellationToken))
        {
            return "Đơn hàng đã có phiếu xuất kho.";
        }

        if (actualLines is not null)
        {
            var error = await SetReservationAsync(order, actualLines, cancellationToken);
            if (error is not null) return error;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        var current = await dbContext.OrderMaterials
            .Where(x => x.OrderId == order.Id && x.IsReserved)
            .OrderBy(x => x.MaterialId)
            .ToListAsync(cancellationToken);
        var document = new InventoryDocument
        {
            Type = "ORDER_ISSUE",
            OrderId = order.Id,
            OrderCodeSnapshot = order.OrderCode,
            SourceKey = sourceKey,
            Note = current.Count == 0 ? "Đơn không dùng nguyên liệu" : null,
            OccurredAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = actor
        };

        foreach (var line in current)
        {
            var balance = await LockBalanceAsync(line.MaterialId, cancellationToken)
                ?? throw new InvalidOperationException("Thiếu số dư nguyên liệu.");
            if (balance.OnHand < line.Quantity)
            {
                var material = await dbContext.Materials.FirstAsync(x => x.Id == line.MaterialId, cancellationToken);
                return $"Tồn thực tế của {material.Name} không đủ để hoàn thành đơn.";
            }
            balance.OnHand -= line.Quantity;
            balance.Reserved -= line.Quantity;
            balance.UpdatedAt = DateTime.UtcNow;
            line.IsReserved = false;
            line.UpdatedAt = DateTime.UtcNow;
            document.Lines.Add(new InventoryDocumentLine
            {
                MaterialId = line.MaterialId,
                QuantityDelta = -line.Quantity
            });
        }

        dbContext.InventoryDocuments.Add(document);
        return null;
    }

    public async Task<string?> PostDocumentAsync(
        InventoryDocument document,
        CancellationToken cancellationToken = default)
    {
        var grouped = document.Lines.GroupBy(x => x.MaterialId)
            .Select(x => new { MaterialId = x.Key, Delta = x.Sum(line => line.QuantityDelta) })
            .OrderBy(x => x.MaterialId);
        foreach (var line in grouped)
        {
            var balance = await LockBalanceAsync(line.MaterialId, cancellationToken);
            if (balance is null) return $"Nguyên liệu {line.MaterialId} không tồn tại.";
            if (balance.OnHand + line.Delta < 0)
            {
                return $"Tồn nguyên liệu {line.MaterialId} không đủ.";
            }
            balance.OnHand += line.Delta;
            balance.UpdatedAt = DateTime.UtcNow;
        }
        dbContext.InventoryDocuments.Add(document);
        return null;
    }

    public async Task<string?> PostOrderReturnAsync(
        InventoryDocument document,
        CancellationToken cancellationToken = default)
    {
        var code = document.OrderCodeSnapshot!;
        var issues = await dbContext.InventoryDocuments
            .FromSqlInterpolated($"SELECT * FROM \"InventoryDocuments\" WHERE \"Type\" = 'ORDER_ISSUE' AND \"OrderCodeSnapshot\" = {code} FOR UPDATE")
            .ToListAsync(cancellationToken);
        var issue = issues.SingleOrDefault();
        if (issue is null) return "Không tìm thấy phiếu xuất của đơn hàng.";

        var issued = await dbContext.InventoryDocumentLines.AsNoTracking()
            .Where(x => x.InventoryDocumentId == issue.Id)
            .GroupBy(x => x.MaterialId)
            .Select(x => new { MaterialId = x.Key, Quantity = -x.Sum(line => line.QuantityDelta) })
            .ToListAsync(cancellationToken);
        var returned = await dbContext.InventoryDocumentLines.AsNoTracking()
            .Where(x => x.InventoryDocument!.Type == "RETURN" &&
                        x.InventoryDocument.OrderCodeSnapshot == code)
            .GroupBy(x => x.MaterialId)
            .Select(x => new { MaterialId = x.Key, Quantity = x.Sum(line => line.QuantityDelta) })
            .ToListAsync(cancellationToken);
        foreach (var line in document.Lines.GroupBy(x => x.MaterialId))
        {
            var issuedQuantity = issued.FirstOrDefault(x => x.MaterialId == line.Key)?.Quantity ?? 0;
            var returnedQuantity = returned.FirstOrDefault(x => x.MaterialId == line.Key)?.Quantity ?? 0;
            if (line.Sum(x => x.QuantityDelta) > issuedQuantity - returnedQuantity)
                return $"Số lượng trả của nguyên liệu {line.Key} vượt lượng đã xuất còn lại.";
        }

        return await PostDocumentAsync(document, cancellationToken);
    }

    public async Task<InventoryDocument> PostCountAsync(
        int materialId,
        decimal countedQuantity,
        string reason,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var balance = await LockBalanceAsync(materialId, cancellationToken)
            ?? throw new InvalidOperationException("Nguyên liệu không tồn tại.");
        var hasHistory = await dbContext.InventoryDocumentLines
            .AnyAsync(x => x.MaterialId == materialId, cancellationToken);
        var document = new InventoryDocument
        {
            Type = hasHistory ? "ADJUSTMENT" : "OPENING",
            Note = reason,
            OccurredAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = actor,
            Lines =
            [
                new InventoryDocumentLine
                {
                    MaterialId = materialId,
                    QuantityDelta = countedQuantity - balance.OnHand
                }
            ]
        };
        balance.OnHand = countedQuantity;
        balance.UpdatedAt = DateTime.UtcNow;
        dbContext.InventoryDocuments.Add(document);
        return document;
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException postgres &&
            postgres.SqlState == PostgresErrorCodes.UniqueViolation &&
            postgres.ConstraintName == "IX_Materials_Code")
        {
            throw new InventoryValidationException("Mã nguyên liệu đã tồn tại.");
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException postgres &&
            postgres.SqlState == PostgresErrorCodes.UniqueViolation &&
            postgres.ConstraintName == "IX_InventoryDocuments_SourceKey")
        {
            var key = dbContext.ChangeTracker.Entries<InventoryDocument>()
                .FirstOrDefault(x => x.State == EntityState.Added)?.Entity.SourceKey ?? string.Empty;
            throw new InventoryDuplicateDocumentException(key);
        }
    }

    private async Task<MaterialBalance?> LockBalanceAsync(int materialId, CancellationToken cancellationToken)
    {
        var rows = await dbContext.MaterialBalances
            .FromSqlInterpolated($"SELECT * FROM \"MaterialBalances\" WHERE \"MaterialId\" = {materialId} FOR UPDATE")
            .ToListAsync(cancellationToken);
        return rows.SingleOrDefault();
    }
}
