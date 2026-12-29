using ClosedXML.Excel;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;

namespace FlowerShop.Infrastructure.Exports;

public sealed class DashboardReportExporter : IDashboardReportExporter
{
    private const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public Task<DashboardReportFile> ExportMonthlyReportAsync(
        DashboardMonthResponse month,
        IReadOnlyList<RevenueChartResponse> revenueChart,
        IReadOnlyList<DashboardCompletedOrderReportRow> completedOrders,
        IReadOnlyList<DashboardCashTransactionReportRow> cashTransactions,
        CancellationToken cancellationToken = default)
    {
        using var workbook = new XLWorkbook();
        AddSummarySheet(workbook, month);
        AddRevenueSheet(workbook, revenueChart);
        AddTransactionsSheet(workbook, month, completedOrders, cashTransactions);

        using var output = new MemoryStream();
        workbook.SaveAs(output);

        var fileName = $"dashboard-report-{month.From[..7]}.xlsx";
        return Task.FromResult(new DashboardReportFile(fileName, ContentType, output.ToArray()));
    }

    private static void AddSummarySheet(XLWorkbook workbook, DashboardMonthResponse month)
    {
        var worksheet = workbook.Worksheets.Add("Tổng quan");
        worksheet.Cell(1, 1).Value = $"Báo cáo dashboard {month.Title}";
        worksheet.Range(1, 1, 1, 2).Merge();
        worksheet.Cell(1, 1).Style.Font.Bold = true;
        worksheet.Cell(1, 1).Style.Font.FontSize = 15;

        worksheet.Cell(3, 1).Value = "Chỉ số";
        worksheet.Cell(3, 2).Value = "Giá trị";
        worksheet.Range(3, 1, 3, 2).Style.Font.Bold = true;

        var rows = new (string Label, object? Value)[]
        {
            ("Từ ngày", month.From),
            ("Đến ngày", month.To),
            ("Tổng đơn", month.TotalOrders),
            ("Chờ duyệt", month.PendingApprovalOrders),
            ("Đã tạo", month.CreatedOrders),
            ("Đang xử lý", month.ProcessingOrders),
            ("Đã giao", month.DeliveredOrders),
            ("Hoàn thành", month.CompletedOrders),
            ("Đã hủy", month.CancelledOrders),
            ("Tổng doanh thu hoàn thành theo ngày giao", month.TotalRevenue),
            ("Tổng thu", month.TotalIncome),
            ("Tổng chi", month.TotalExpense),
            ("Lợi nhuận tạm tính", month.EstimatedProfit)
        };

        for (var index = 0; index < rows.Length; index++)
        {
            var row = index + 4;
            worksheet.Cell(row, 1).Value = rows[index].Label;
            SetCellValue(worksheet.Cell(row, 2), rows[index].Value);
        }

        worksheet.Column(1).AdjustToContents();
        worksheet.Column(2).AdjustToContents();
        worksheet.Column(2).Style.NumberFormat.Format = "#,##0";
    }

    private static void AddRevenueSheet(
        XLWorkbook workbook,
        IReadOnlyList<RevenueChartResponse> revenueChart)
    {
        var worksheet = workbook.Worksheets.Add("Doanh thu ngày");
        worksheet.Cell(1, 1).Value = "Ngày giao";
        worksheet.Cell(1, 2).Value = "Doanh thu";
        worksheet.Range(1, 1, 1, 2).Style.Font.Bold = true;

        for (var index = 0; index < revenueChart.Count; index++)
        {
            var row = index + 2;
            worksheet.Cell(row, 1).Value = revenueChart[index].Date;
            worksheet.Cell(row, 1).Style.DateFormat.Format = "dd/MM/yyyy";
            worksheet.Cell(row, 2).Value = revenueChart[index].Revenue;
            worksheet.Cell(row, 2).Style.NumberFormat.Format = "#,##0";
        }

        worksheet.Columns().AdjustToContents();
    }

    private static void AddTransactionsSheet(
        XLWorkbook workbook,
        DashboardMonthResponse month,
        IReadOnlyList<DashboardCompletedOrderReportRow> completedOrders,
        IReadOnlyList<DashboardCashTransactionReportRow> cashTransactions)
    {
        var worksheet = workbook.Worksheets.Add("Chi tiết giao dịch");
        worksheet.Cell(1, 1).Value = $"Chi tiết giao dịch {month.Title}";
        worksheet.Range(1, 1, 1, 7).Merge();
        worksheet.Cell(1, 1).Style.Font.Bold = true;
        worksheet.Cell(1, 1).Style.Font.FontSize = 15;

        worksheet.Cell(3, 1).Value = "Nguồn";
        worksheet.Cell(3, 2).Value = "Ngày";
        worksheet.Cell(3, 3).Value = "Loại";
        worksheet.Cell(3, 4).Value = "Mã";
        worksheet.Cell(3, 5).Value = "Khách hàng / Danh mục";
        worksheet.Cell(3, 6).Value = "Số tiền";
        worksheet.Cell(3, 7).Value = "Ghi chú";
        worksheet.Range(3, 1, 3, 7).Style.Font.Bold = true;

        var row = 4;
        foreach (var order in completedOrders.OrderBy(x => x.DeliveryTime).ThenBy(x => x.Id))
        {
            worksheet.Cell(row, 1).Value = "Đơn hàng hoàn thành";
            worksheet.Cell(row, 2).Value = order.DeliveryTime;
            worksheet.Cell(row, 2).Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
            worksheet.Cell(row, 3).Value = "Doanh thu đơn hàng";
            worksheet.Cell(row, 4).Value = order.OrderCode;
            worksheet.Cell(row, 5).Value = string.IsNullOrWhiteSpace(order.CustomerPhone)
                ? order.CustomerName
                : $"{order.CustomerName} - {order.CustomerPhone}";
            worksheet.Cell(row, 6).Value = order.TotalPaidAmount;
            worksheet.Cell(row, 6).Style.NumberFormat.Format = "#,##0";
            worksheet.Cell(row, 7).Value = string.Empty;
            row++;
        }

        if (!month.CanViewFinance)
        {
            worksheet.Cell(row, 1).Value = "Thu chi thủ công";
            worksheet.Cell(row, 7).Value = "Không có quyền xem giao dịch thu chi.";
            worksheet.Columns().AdjustToContents();
            return;
        }

        foreach (var transaction in cashTransactions.OrderBy(x => x.TransactionDate).ThenBy(x => x.Id))
        {
            worksheet.Cell(row, 1).Value = "Thu chi thủ công";
            worksheet.Cell(row, 2).Value = transaction.TransactionDate;
            worksheet.Cell(row, 2).Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
            worksheet.Cell(row, 3).Value = GetTransactionTypeLabel(transaction.Type);
            worksheet.Cell(row, 4).Value = transaction.Id;
            worksheet.Cell(row, 5).Value = transaction.Category;
            worksheet.Cell(row, 6).Value = transaction.Amount;
            worksheet.Cell(row, 6).Style.NumberFormat.Format = "#,##0";
            worksheet.Cell(row, 7).Value = transaction.Description ?? string.Empty;
            row++;
        }

        worksheet.Columns().AdjustToContents();
    }

    private static void SetCellValue(IXLCell cell, object? value)
    {
        switch (value)
        {
            case null:
                cell.Value = "Không có quyền xem";
                break;
            case int intValue:
                cell.Value = intValue;
                break;
            case decimal decimalValue:
                cell.Value = decimalValue;
                break;
            case string stringValue:
                cell.Value = stringValue;
                break;
        }
    }

    private static string GetTransactionTypeLabel(string type)
    {
        return type switch
        {
            "INCOME" => "Thu",
            "EXPENSE" => "Chi",
            _ => type
        };
    }
}
