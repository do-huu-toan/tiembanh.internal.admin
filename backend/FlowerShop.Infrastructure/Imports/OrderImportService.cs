using ClosedXML.Excel;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using Microsoft.Extensions.Logging;

namespace FlowerShop.Infrastructure.Imports;

internal sealed class ParsedOrderImportRow
{
    public int RowNumber { get; init; }
    public string OrderSource { get; init; } = "OTHER";
    public string CustomerName { get; init; } = "Vãng lai";
    public string CustomerAddress { get; init; } = "Tại cửa hàng";
    public string ProductName { get; init; } = "Hoa";
    public string Status { get; init; } = "CREATED";
    public DateTime CreatedAt { get; init; }
    public DateTime? DeliveryTime { get; init; }
    public decimal TotalAmount { get; init; }
    public decimal DepositAmount { get; init; }
    public decimal RemainingAmount { get; init; }
    public decimal CompletionPaymentAmount { get; init; }
    public string DepositPaymentMethod { get; init; } = "CASH";
    public string? CompletionPaymentMethod { get; init; }
    public decimal TotalPaidAmount { get; init; }
    public string? Note { get; init; }
    public string OriginalStatus { get; init; } = string.Empty;
    public string? OriginalPaymentMethod { get; init; }
    public List<string> Errors { get; } = [];

    public OrderImportPreviewRowResponse ToResponse()
    {
        return new OrderImportPreviewRowResponse(
            RowNumber,
            OrderSource,
            CustomerName,
            CustomerAddress,
            ProductName,
            Status,
            CreatedAt,
            DeliveryTime,
            TotalAmount,
            DepositAmount,
            RemainingAmount,
            CompletionPaymentAmount,
            DepositPaymentMethod,
            CompletionPaymentMethod,
            TotalPaidAmount,
            Note,
            OriginalStatus,
            OriginalPaymentMethod);
    }
}

public class OrderImportService(ILogger<OrderImportService> logger) : IOrderImportService
{
    private const string MainSheetName = "Đơn đặt hàng";
    private static readonly string[] RequiredHeaders =
    [
        "Kênh liên hệ",
        "Khách hàng",
        "Đơn đặt hàng",
        "Trạng thái",
        "Ngày đặt hàng",
        "Ngày đến nơi muộn nhất",
        "Phí phụ",
        "Cọc",
        "Còn lại",
        "Tổng",
        "Hình thức TT",
        "Ghi chú"
    ];

    public Task<OrderImportPreviewResult> PreviewAsync(OrderImportFile file)
    {
        logger.LogInformation("Parsing order import file FileName={FileName} FileSize={FileSize}", file.FileName, file.Length);
        if (file.Length == 0)
        {
            logger.LogWarning("Order import file is empty FileName={FileName}", file.FileName);
            return Task.FromResult(CreateSimpleErrorWorkbookResult(file.FileName, "File import đang trống."));
        }

        using var workbook = new XLWorkbook(file.Content);
        var worksheet = workbook.Worksheets.FirstOrDefault(x => x.Name == MainSheetName) ?? workbook.Worksheets.FirstOrDefault();
        if (worksheet is null)
        {
            logger.LogWarning("Order import file has no usable worksheet FileName={FileName}", file.FileName);
            return Task.FromResult(CreateSimpleErrorWorkbookResult(file.FileName, "Không tìm thấy sheet dữ liệu đơn hàng."));
        }

        var headerErrors = ValidateHeaders(worksheet);
        if (headerErrors.Count > 0)
        {
            logger.LogWarning(
                "Order import header validation failed FileName={FileName} HeaderErrorCount={HeaderErrorCount}",
                file.FileName,
                headerErrors.Count);
            return Task.FromResult(CreateHeaderErrorWorkbookResult(file.FileName, workbook, worksheet, headerErrors));
        }

        var rows = ParseRows(worksheet);
        if (rows.Count == 0)
        {
            logger.LogWarning("Order import file contains no data rows FileName={FileName}", file.FileName);
            return Task.FromResult(CreateSimpleErrorWorkbookResult(file.FileName, "File import chưa có dữ liệu đơn hàng."));
        }

        var rowsWithErrors = rows.Where(x => x.Errors.Count > 0).ToList();
        if (rowsWithErrors.Count > 0)
        {
            logger.LogWarning(
                "Order import row validation failed FileName={FileName} TotalRows={TotalRows} InvalidRows={InvalidRows}",
                file.FileName,
                rows.Count,
                rowsWithErrors.Count);
            return Task.FromResult(CreateRowErrorWorkbookResult(file.FileName, workbook, worksheet, rowsWithErrors));
        }

        logger.LogInformation("Order import file parsed successfully FileName={FileName} RowCount={RowCount}", file.FileName, rows.Count);

        return Task.FromResult(new OrderImportPreviewResult
        {
            Success = true,
            Preview = new OrderImportPreviewResponse(
                file.FileName,
                rows.Count,
                rows.Select(x => x.ToResponse()).ToList())
        });
    }

    private static List<string> ValidateHeaders(IXLWorksheet worksheet)
    {
        var errors = new List<string>();
        for (var index = 0; index < RequiredHeaders.Length; index++)
        {
            var actual = worksheet.Cell(1, index + 1).GetString().Trim();
            if (!string.Equals(actual, RequiredHeaders[index], StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"Cột {index + 1} phải là '{RequiredHeaders[index]}'.");
            }
        }

        return errors;
    }

    private static List<ParsedOrderImportRow> ParseRows(IXLWorksheet worksheet)
    {
        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;
        var rows = new List<ParsedOrderImportRow>();

        for (var rowNumber = 3; rowNumber <= lastRow; rowNumber++)
        {
            var row = worksheet.Row(rowNumber);
            if (IsBlankRow(row))
            {
                continue;
            }

            rows.Add(ParseRow(row));
        }

        return rows;
    }

    private static ParsedOrderImportRow ParseRow(IXLRow row)
    {
        var rawChannel = GetTrimmedString(row.Cell(1));
        var rawCustomer = GetTrimmedString(row.Cell(2));
        var rawProduct = GetTrimmedString(row.Cell(3));
        var rawStatus = GetTrimmedString(row.Cell(4));
        var rawOrderDate = GetDate(row.Cell(5));
        var rawDeliveryDate = GetDate(row.Cell(6));
        var rawDeposit = GetDecimal(row.Cell(8));
        var rawRemaining = GetDecimal(row.Cell(9));
        var rawTotal = GetDecimal(row.Cell(10));
        var rawPaymentMethod = GetTrimmedString(row.Cell(11));
        var rawNote = GetTrimmedString(row.Cell(12));

        var depositAmount = rawDeposit ?? 0m;
        var remainingAmount = rawRemaining ?? 0m;
        var totalAmount = rawTotal ?? 0m;
        var hasRemainingValue = rawRemaining.HasValue;
        var createdAt = rawOrderDate ?? rawDeliveryDate ?? DateTime.UtcNow;
        var deliveryTime = rawDeliveryDate;
        var normalizedSource = NormalizeOrderSource(rawChannel);
        var normalizedStatus = NormalizeImportedStatus(rawStatus, hasRemainingValue, remainingAmount);
        var (depositPaymentMethod, completionPaymentMethod) = NormalizeImportedPaymentMethods(rawPaymentMethod);
        var completionPaymentAmount = hasRemainingValue
            ? 0m
            : Math.Max(totalAmount - depositAmount, 0m);
        var totalPaidAmount = hasRemainingValue
            ? depositAmount
            : Math.Max(depositAmount, totalAmount);

        var parsedRow = new ParsedOrderImportRow
        {
            RowNumber = row.RowNumber(),
            OrderSource = normalizedSource,
            CustomerName = string.IsNullOrWhiteSpace(rawCustomer) ? "Vãng lai" : rawCustomer!,
            CustomerAddress = "Tại cửa hàng",
            ProductName = string.IsNullOrWhiteSpace(rawProduct) ? "Hoa" : rawProduct!,
            Status = normalizedStatus,
            CreatedAt = EnsureUtc(createdAt),
            DeliveryTime = deliveryTime is null ? null : EnsureUtc(deliveryTime.Value),
            TotalAmount = totalAmount,
            DepositAmount = depositAmount,
            RemainingAmount = remainingAmount,
            CompletionPaymentAmount = normalizedStatus == "COMPLETED" ? completionPaymentAmount : 0m,
            DepositPaymentMethod = depositPaymentMethod,
            CompletionPaymentMethod = normalizedStatus == "COMPLETED" && completionPaymentAmount > 0 ? completionPaymentMethod : null,
            TotalPaidAmount = normalizedStatus == "COMPLETED" ? totalPaidAmount : depositAmount,
            Note = string.IsNullOrWhiteSpace(rawNote) ? null : rawNote,
            OriginalStatus = rawStatus ?? string.Empty,
            OriginalPaymentMethod = rawPaymentMethod
        };

        if (!rawTotal.HasValue || totalAmount <= 0)
        {
            parsedRow.Errors.Add("Cột Tổng phải lớn hơn 0.");
        }

        if (!string.IsNullOrWhiteSpace(rawStatus) && !IsSupportedImportStatus(rawStatus))
        {
            parsedRow.Errors.Add("Cột Trạng thái không được hỗ trợ.");
        }

        if (depositAmount < 0)
        {
            parsedRow.Errors.Add("Cột Cọc không được âm.");
        }

        if (remainingAmount < 0)
        {
            parsedRow.Errors.Add("Cột Còn lại không được âm.");
        }

        if (hasRemainingValue && depositAmount + remainingAmount != totalAmount)
        {
            parsedRow.Errors.Add("Cọc + Còn lại phải bằng Tổng.");
        }

        if (!hasRemainingValue && depositAmount > totalAmount && normalizedStatus != "COMPLETED")
        {
            parsedRow.Errors.Add("Dòng đã thanh toán hết phải được import ở trạng thái Hoàn thành.");
        }

        if (normalizedStatus == "COMPLETED" && parsedRow.TotalPaidAmount < parsedRow.TotalAmount)
        {
            parsedRow.Errors.Add("Dòng hoàn thành phải thanh toán đủ tổng tiền.");
        }

        if (string.IsNullOrWhiteSpace(rawPaymentMethod))
        {
            parsedRow.Errors.Add("Cột Hình thức TT là bắt buộc.");
        }
        else if (!IsSupportedImportPaymentMethod(rawPaymentMethod))
        {
            parsedRow.Errors.Add("Cột Hình thức TT không hợp lệ.");
        }

        return parsedRow;
    }

    private static bool IsBlankRow(IXLRow row)
    {
        for (var column = 1; column <= 12; column++)
        {
            if (!row.Cell(column).IsEmpty())
            {
                return false;
            }
        }

        return true;
    }

    private static string? GetTrimmedString(IXLCell cell)
    {
        if (cell.IsEmpty())
        {
            return null;
        }

        var value = cell.GetFormattedString().Trim();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static decimal? GetDecimal(IXLCell cell)
    {
        if (cell.IsEmpty())
        {
            return null;
        }

        return cell.TryGetValue<decimal>(out var decimalValue)
            ? decimalValue
            : null;
    }

    private static DateTime? GetDate(IXLCell cell)
    {
        if (cell.IsEmpty())
        {
            return null;
        }

        return cell.TryGetValue<DateTime>(out var dateValue)
            ? dateValue
            : null;
    }

    private static DateTime EnsureUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime()
        };
    }

    private static string NormalizeOrderSource(string? rawValue)
    {
        var normalized = rawValue?.Trim().ToUpperInvariant();
        return normalized switch
        {
            "ZALO" => "ZALO",
            "INSTAGRAM" => "INSTAGRAM",
            "INTAGRAM" => "INSTAGRAM",
            "TIKTOK" => "TIKTOK",
            "VÃNG LAI" => "WALK_IN",
            "VÃNG LẠI" => "WALK_IN",
            "VANG LAI" => "WALK_IN",
            "WALK_IN" => "WALK_IN",
            null or "" => "OTHER",
            _ => "OTHER"
        };
    }

    private static string NormalizeImportedStatus(string? rawStatus, bool hasRemainingValue, decimal remainingAmount)
    {
        var normalized = rawStatus?.Trim().ToUpperInvariant();
        return normalized switch
        {
            "ĐÃ ĐẶT HÀNG" => "CREATED",
            "ĐÃ PHÊ DUYỆT" => "PROCESSING",
            "ĐÃ GIAO HÀNG" => hasRemainingValue && remainingAmount > 0 ? "DELIVERED" : "COMPLETED",
            null or "" => hasRemainingValue && remainingAmount > 0 ? "CREATED" : "COMPLETED",
            _ => hasRemainingValue && remainingAmount > 0 ? "PROCESSING" : "COMPLETED"
        };
    }

    private static (string DepositPaymentMethod, string CompletionPaymentMethod) NormalizeImportedPaymentMethods(string? rawValue)
    {
        var normalized = rawValue?.Trim().ToUpperInvariant().Replace(" ", string.Empty);
        return normalized switch
        {
            "CK" => ("BANK_TRANSFER", "BANK_TRANSFER"),
            "TM" => ("CASH", "CASH"),
            "CK-TM" => ("BANK_TRANSFER", "CASH"),
            "TM-CK" => ("CASH", "BANK_TRANSFER"),
            _ => ("CASH", "CASH")
        };
    }

    private static bool IsSupportedImportStatus(string rawStatus)
    {
        var normalized = rawStatus.Trim().ToUpperInvariant();
        return normalized is "ĐÃ ĐẶT HÀNG" or "ĐÃ PHÊ DUYỆT" or "ĐÃ GIAO HÀNG";
    }

    private static bool IsSupportedImportPaymentMethod(string rawValue)
    {
        var normalized = rawValue.Trim().ToUpperInvariant().Replace(" ", string.Empty);
        return normalized is "CK" or "TM" or "CK-TM" or "TM-CK";
    }

    private static OrderImportPreviewResult CreateHeaderErrorWorkbookResult(
        string originalFileName,
        XLWorkbook workbook,
        IXLWorksheet worksheet,
        IReadOnlyList<string> headerErrors)
    {
        var errorColumn = (worksheet.LastColumnUsed()?.ColumnNumber() ?? RequiredHeaders.Length) + 1;
        worksheet.Cell(1, errorColumn).Value = "Error";
        worksheet.Cell(2, errorColumn).Value = string.Join(" ", headerErrors);
        worksheet.Column(errorColumn).AdjustToContents();

        return CreateWorkbookResult(originalFileName, workbook, "File import không đúng mẫu template.");
    }

    private static OrderImportPreviewResult CreateRowErrorWorkbookResult(
        string originalFileName,
        XLWorkbook workbook,
        IXLWorksheet worksheet,
        IReadOnlyList<ParsedOrderImportRow> rowsWithErrors)
    {
        var errorColumn = (worksheet.LastColumnUsed()?.ColumnNumber() ?? RequiredHeaders.Length) + 1;
        worksheet.Cell(1, errorColumn).Value = "Error";
        worksheet.Cell(1, errorColumn).Style.Font.Bold = true;

        foreach (var row in rowsWithErrors)
        {
            worksheet.Cell(row.RowNumber, errorColumn).Value = string.Join("; ", row.Errors);
        }

        worksheet.Column(errorColumn).AdjustToContents();
        return CreateWorkbookResult(originalFileName, workbook, "File import có dữ liệu chưa hợp lệ.");
    }

    private static OrderImportPreviewResult CreateSimpleErrorWorkbookResult(string originalFileName, string errorMessage)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Lỗi import");
        worksheet.Cell(1, 1).Value = "Error";
        worksheet.Cell(2, 1).Value = errorMessage;
        worksheet.Column(1).AdjustToContents();

        return CreateWorkbookResult(originalFileName, workbook, errorMessage);
    }

    private static OrderImportPreviewResult CreateWorkbookResult(string originalFileName, XLWorkbook workbook, string errorMessage)
    {
        using var output = new MemoryStream();
        workbook.SaveAs(output);

        return new OrderImportPreviewResult
        {
            Success = false,
            ErrorFileBytes = output.ToArray(),
            ErrorFileName = $"Import_Order_Errors_{Path.GetFileNameWithoutExtension(originalFileName)}.xlsx",
            ErrorMessage = errorMessage
        };
    }
}
