using FlowerShop.Api.Authorization;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class DashboardController(IDashboardService dashboardService) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryResponse>> GetSummary(
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken cancellationToken)
    {
        var canViewDashboardFinance = PermissionHelper.CanAccess(
            User,
            "dashboard-finance");
        return Ok(await dashboardService.GetSummaryAsync(
            canViewDashboardFinance,
            year,
            month,
            cancellationToken));
    }

    [HttpGet("revenue-chart")]
    [PermissionAuthorize("dashboard-finance")]
    public async Task<ActionResult<IEnumerable<RevenueChartResponse>>> GetRevenueChart(
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken cancellationToken)
    {
        return Ok(await dashboardService.GetRevenueChartAsync(
            year,
            month,
            cancellationToken));
    }

    [HttpGet("monthly-report/export")]
    [PermissionAuthorize("dashboard-finance")]
    public async Task<IActionResult> ExportMonthlyReport(
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken cancellationToken)
    {
        var canViewDashboardFinance = PermissionHelper.CanAccess(
            User,
            "dashboard-finance");
        var report = await dashboardService.ExportMonthlyReportAsync(
            canViewDashboardFinance,
            year,
            month,
            cancellationToken);

        return File(report.Content, report.ContentType, report.FileName);
    }
}
