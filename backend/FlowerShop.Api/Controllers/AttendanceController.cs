using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FlowerShop.Api.Authorization;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.Api.Controllers;

[ApiController]
[Authorize]
[PermissionAuthorize("attendance")]
[Route("api/attendance")]
public class AttendanceController(
    IAttendanceService attendanceService,
    ILogger<AttendanceController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<AttendanceListResponse>> GetAll(
        [FromQuery] string? keyword,
        [FromQuery] int? employeeId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? sortBy = "workDate",
        [FromQuery] string? sortDirection = "desc",
        CancellationToken cancellationToken = default)
    {
        return Ok(await attendanceService.GetAllAsync(
            keyword,
            employeeId,
            fromDate,
            toDate,
            page,
            pageSize,
            sortBy,
            sortDirection,
            cancellationToken));
    }

    [HttpGet("monthly-report")]
    public async Task<ActionResult<IEnumerable<AttendanceMonthlyReportResponse>>> GetMonthlyReport(
        [FromQuery] int month,
        [FromQuery] int year,
        CancellationToken cancellationToken)
    {
        var result = await attendanceService.GetMonthlyReportAsync(
            month,
            year,
            cancellationToken);
        return result.Status == ApplicationResultStatus.ValidationError
            ? BadRequest(result.ErrorMessage)
            : Ok(result.Value);
    }

    [HttpPost]
    public async Task<ActionResult<AttendanceResponse>> Create(
        [FromBody] AttendanceUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var result = await attendanceService.CreateAsync(
            request,
            User.IsInRole("Staff"),
            GetCurrentUserId(),
            cancellationToken);
        if (!result.IsSuccess)
        {
            return BadRequest(result.ErrorMessage);
        }

        logger.LogInformation(
            "Created attendance AttendanceId={AttendanceId}",
            result.Value!.Id);
        return Ok(result.Value);
    }

    [HttpPut("{id:int}")]
    [PermissionAuthorize("attendance-edit")]
    public async Task<ActionResult<AttendanceResponse>> Update(
        int id,
        [FromBody] AttendanceUpdateRequest request,
        CancellationToken cancellationToken)
    {
        var result = await attendanceService.UpdateAsync(id, request, cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == ApplicationResultStatus.ValidationError)
        {
            return BadRequest(result.ErrorMessage);
        }

        logger.LogInformation(
            "Updated attendance AttendanceId={AttendanceId}",
            result.Value!.Id);
        return Ok(result.Value);
    }

    [HttpDelete("{id:int}")]
    [PermissionAuthorize("attendance-delete")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await attendanceService.DeleteAsync(id, cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            return NotFound();
        }

        logger.LogInformation("Soft deleted attendance AttendanceId={AttendanceId}", id);
        return NoContent();
    }

    private int? GetCurrentUserId()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier) ??
                          User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return int.TryParse(userIdValue, out var userId) ? userId : null;
    }
}
