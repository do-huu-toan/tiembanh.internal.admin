using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;
using FlowerShop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Infrastructure.Repositories;

public sealed class AttendanceRepository(AppDbContext dbContext) : IAttendanceRepository
{
    public async Task<AttendancePage> GetPageAsync(
        AttendanceQuery request,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Attendances
            .AsNoTracking()
            .Include(x => x.Employee)
            .Where(x => !x.IsDeleted)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var normalizedKeyword = request.Keyword.Trim().ToLower();
            query = query.Where(x =>
                (x.Employee != null &&
                 (x.Employee.Username.ToLower().Contains(normalizedKeyword) ||
                  (x.Employee.FullName != null &&
                   x.Employee.FullName.ToLower().Contains(normalizedKeyword)))) ||
                (x.Note != null && x.Note.ToLower().Contains(normalizedKeyword)));
        }

        if (request.EmployeeId.HasValue)
        {
            query = query.Where(x => x.EmployeeId == request.EmployeeId.Value);
        }

        if (request.FromDate.HasValue)
        {
            var from = request.FromDate.Value.Date;
            query = query.Where(x => x.WorkDate >= from);
        }

        if (request.ToDate.HasValue)
        {
            var to = request.ToDate.Value.Date.AddDays(1);
            query = query.Where(x => x.WorkDate < to);
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await ApplySort(query, request.SortBy, request.SortDirection)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new AttendancePage(rows, total);
    }

    public async Task<IReadOnlyList<Attendance>> GetMonthlyAsync(
        DateTime start,
        DateTime end,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Attendances
            .AsNoTracking()
            .Include(x => x.Employee)
            .Where(x => !x.IsDeleted && x.WorkDate >= start && x.WorkDate < end)
            .ToListAsync(cancellationToken);
    }

    public Task<Attendance?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Attendances
            .Include(x => x.Employee)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
    }

    public Task<bool> ExistsAsync(
        int employeeId,
        DateTime workDate,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Attendances.AnyAsync(
            x => !x.IsDeleted &&
                 x.EmployeeId == employeeId &&
                 x.WorkDate == workDate,
            cancellationToken);
    }

    public async Task AddAsync(
        Attendance attendance,
        CancellationToken cancellationToken = default)
    {
        dbContext.Attendances.Add(attendance);
        await dbContext.SaveChangesAsync(cancellationToken);
        await dbContext.Entry(attendance)
            .Reference(x => x.Employee)
            .LoadAsync(cancellationToken);
    }

    public Task UpdateAsync(
        Attendance attendance,
        CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    private static IOrderedQueryable<Attendance> ApplySort(
        IQueryable<Attendance> query,
        string? sortBy,
        string? sortDirection)
    {
        var descending = string.Equals(
            sortDirection,
            "desc",
            StringComparison.OrdinalIgnoreCase);
        var normalizedSortBy = sortBy?.Trim().ToLowerInvariant();

        return normalizedSortBy switch
        {
            "employee" => descending
                ? query.OrderByDescending(x => x.Employee!.FullName ?? x.Employee!.Username)
                    .ThenByDescending(x => x.WorkDate)
                : query.OrderBy(x => x.Employee!.FullName ?? x.Employee!.Username)
                    .ThenByDescending(x => x.WorkDate),
            "arrivedat" => descending
                ? query.OrderByDescending(x => x.ArrivedAt).ThenByDescending(x => x.Id)
                : query.OrderBy(x => x.ArrivedAt).ThenByDescending(x => x.Id),
            "leftat" => descending
                ? query.OrderByDescending(x => x.LeftAt).ThenByDescending(x => x.Id)
                : query.OrderBy(x => x.LeftAt).ThenByDescending(x => x.Id),
            "workedminutes" => descending
                ? query.OrderByDescending(x => x.WorkedMinutes).ThenByDescending(x => x.Id)
                : query.OrderBy(x => x.WorkedMinutes).ThenByDescending(x => x.Id),
            _ => descending
                ? query.OrderByDescending(x => x.WorkDate).ThenByDescending(x => x.Id)
                : query.OrderBy(x => x.WorkDate).ThenByDescending(x => x.Id)
        };
    }
}
