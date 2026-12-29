using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Services;

public sealed class AttendanceService(
    IAttendanceRepository attendanceRepository,
    IUserRepository userRepository) : IAttendanceService
{
    private const int DefaultPage = 1;
    private const int MaxPageSize = 100;

    public async Task<AttendanceListResponse> GetAllAsync(
        string? keyword,
        int? employeeId,
        DateTime? fromDate,
        DateTime? toDate,
        int page,
        int pageSize,
        string? sortBy,
        string? sortDirection,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(DefaultPage, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var result = await attendanceRepository.GetPageAsync(
            new AttendanceQuery(
                keyword,
                employeeId,
                fromDate,
                toDate,
                page,
                pageSize,
                sortBy,
                sortDirection),
            cancellationToken);

        return new AttendanceListResponse(
            result.Items.Select(MapAttendance).ToList(),
            result.Total,
            page,
            pageSize);
    }

    public async Task<ApplicationResult<IReadOnlyList<AttendanceMonthlyReportResponse>>> GetMonthlyReportAsync(
        int month,
        int year,
        CancellationToken cancellationToken = default)
    {
        if (month is < 1 or > 12)
        {
            return ApplicationResult<IReadOnlyList<AttendanceMonthlyReportResponse>>.ValidationError(
                "Tháng không hợp lệ.");
        }

        if (year is < 2000 or > 3000)
        {
            return ApplicationResult<IReadOnlyList<AttendanceMonthlyReportResponse>>.ValidationError(
                "Năm không hợp lệ.");
        }

        var start = new DateTime(year, month, 1);
        var end = start.AddMonths(1);
        var rows = await attendanceRepository.GetMonthlyAsync(start, end, cancellationToken);
        var response = rows
            .GroupBy(x => new
            {
                x.EmployeeId,
                Name = x.Employee is null
                    ? $"Nhân viên #{x.EmployeeId}"
                    : x.Employee.FullName ?? x.Employee.Username
            })
            .Select(group => new AttendanceMonthlyReportResponse(
                group.Key.EmployeeId,
                group.Key.Name,
                group.Count(),
                group.Sum(x => x.WorkedMinutes),
                ToWorkedHours(group.Sum(x => x.WorkedMinutes))))
            .OrderBy(x => x.EmployeeName)
            .ToList();

        return ApplicationResult<IReadOnlyList<AttendanceMonthlyReportResponse>>.Success(response);
    }

    public async Task<ApplicationResult<AttendanceResponse>> CreateAsync(
        AttendanceUpsertRequest request,
        bool isStaff,
        int? currentUserId,
        CancellationToken cancellationToken = default)
    {
        var employeeId = isStaff ? currentUserId ?? request.EmployeeId : request.EmployeeId;
        if (!await userRepository.IsActiveAsync(employeeId, cancellationToken))
        {
            return ApplicationResult<AttendanceResponse>.ValidationError(
                "Nhân viên không hợp lệ.");
        }

        var timeValidation = ValidateTimeRange(request.ArrivedAt, request.LeftAt);
        if (timeValidation is not null)
        {
            return ApplicationResult<AttendanceResponse>.ValidationError(timeValidation);
        }

        var workDate = request.WorkDate.Date;
        if (await attendanceRepository.ExistsAsync(employeeId, workDate, cancellationToken))
        {
            return ApplicationResult<AttendanceResponse>.ValidationError(
                "Nhân viên đã có bản ghi chấm công trong ngày này.");
        }

        var arrivedAt = ParseTime(request.ArrivedAt)!.Value;
        var leftAt = ParseTime(request.LeftAt)!.Value;
        var attendance = new Attendance
        {
            EmployeeId = employeeId,
            WorkDate = workDate,
            ArrivedAt = arrivedAt,
            LeftAt = leftAt,
            WorkedMinutes = CalculateWorkedMinutes(arrivedAt, leftAt),
            Note = request.Note?.Trim(),
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await attendanceRepository.AddAsync(attendance, cancellationToken);
        return ApplicationResult<AttendanceResponse>.Success(MapAttendance(attendance));
    }

    public async Task<ApplicationResult<AttendanceResponse>> UpdateAsync(
        int id,
        AttendanceUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        var attendance = await attendanceRepository.GetByIdAsync(id, cancellationToken);
        if (attendance is null)
        {
            return ApplicationResult<AttendanceResponse>.NotFound();
        }

        var timeValidation = ValidateTimeRange(request.ArrivedAt, request.LeftAt);
        if (timeValidation is not null)
        {
            return ApplicationResult<AttendanceResponse>.ValidationError(timeValidation);
        }

        var arrivedAt = ParseTime(request.ArrivedAt)!.Value;
        var leftAt = ParseTime(request.LeftAt)!.Value;
        attendance.ArrivedAt = arrivedAt;
        attendance.LeftAt = leftAt;
        attendance.WorkedMinutes = CalculateWorkedMinutes(arrivedAt, leftAt);
        attendance.Note = request.Note?.Trim();
        attendance.UpdatedAt = DateTime.UtcNow;

        await attendanceRepository.UpdateAsync(attendance, cancellationToken);
        return ApplicationResult<AttendanceResponse>.Success(MapAttendance(attendance));
    }

    public async Task<ApplicationResult<bool>> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var attendance = await attendanceRepository.GetByIdAsync(id, cancellationToken);
        if (attendance is null)
        {
            return ApplicationResult<bool>.NotFound();
        }

        attendance.IsDeleted = true;
        attendance.UpdatedAt = DateTime.UtcNow;
        await attendanceRepository.UpdateAsync(attendance, cancellationToken);
        return ApplicationResult<bool>.Success(true);
    }

    private static string? ValidateTimeRange(string arrivedAtValue, string leftAtValue)
    {
        var arrivedAt = ParseTime(arrivedAtValue);
        if (arrivedAt is null)
        {
            return "Giờ đến không hợp lệ.";
        }

        var leftAt = ParseTime(leftAtValue);
        if (leftAt is null)
        {
            return "Giờ về không hợp lệ.";
        }

        return leftAt <= arrivedAt
            ? "Giờ về phải sau giờ đến."
            : null;
    }

    private static TimeSpan? ParseTime(string value)
    {
        return !string.IsNullOrWhiteSpace(value) && TimeSpan.TryParse(value, out var time)
            ? time
            : null;
    }

    private static int CalculateWorkedMinutes(TimeSpan arrivedAt, TimeSpan leftAt)
    {
        return (int)(leftAt - arrivedAt).TotalMinutes;
    }

    private static AttendanceResponse MapAttendance(Attendance attendance)
    {
        var employeeName = attendance.Employee is null
            ? $"Nhân viên #{attendance.EmployeeId}"
            : attendance.Employee.FullName ?? attendance.Employee.Username;

        return new AttendanceResponse(
            attendance.Id,
            attendance.EmployeeId,
            employeeName,
            attendance.WorkDate,
            attendance.ArrivedAt.ToString(@"hh\:mm"),
            attendance.LeftAt.ToString(@"hh\:mm"),
            attendance.WorkedMinutes,
            ToWorkedHours(attendance.WorkedMinutes),
            attendance.Note);
    }

    private static decimal ToWorkedHours(int workedMinutes)
    {
        return Math.Round(workedMinutes / 60m, 2);
    }
}
