using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Repositories;

public interface IAttendanceRepository
{
    Task<AttendancePage> GetPageAsync(AttendanceQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Attendance>> GetMonthlyAsync(DateTime start, DateTime end, CancellationToken cancellationToken = default);
    Task<Attendance?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(int employeeId, DateTime workDate, CancellationToken cancellationToken = default);
    Task AddAsync(Attendance attendance, CancellationToken cancellationToken = default);
    Task UpdateAsync(Attendance attendance, CancellationToken cancellationToken = default);
}
