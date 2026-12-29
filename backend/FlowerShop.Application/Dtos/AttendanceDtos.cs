namespace FlowerShop.Application.Dtos;

public record AttendanceUpsertRequest(
    int EmployeeId,
    DateTime WorkDate,
    string ArrivedAt,
    string LeftAt,
    string? Note);

public record AttendanceUpdateRequest(
    string ArrivedAt,
    string LeftAt,
    string? Note);

public record AttendanceResponse(
    int Id,
    int EmployeeId,
    string EmployeeName,
    DateTime WorkDate,
    string ArrivedAt,
    string LeftAt,
    int WorkedMinutes,
    decimal WorkedHours,
    string? Note);

public record AttendanceListResponse(
    IReadOnlyList<AttendanceResponse> Items,
    int Total,
    int Page,
    int PageSize);

public record AttendanceMonthlyReportResponse(
    int EmployeeId,
    string EmployeeName,
    int WorkingDays,
    int WorkedMinutes,
    decimal WorkedHours);
