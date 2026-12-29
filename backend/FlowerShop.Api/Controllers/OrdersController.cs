using System.Security.Claims;
using FlowerShop.Api.Authorization;
using FlowerShop.Api.Contracts;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class OrdersController(
    IOrderService orderService,
    ILogger<OrdersController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<OrderListResponse>>> GetAll(
        [FromQuery] string? keyword,
        [FromQuery] string? status,
        [FromQuery] DateTime? createdDate,
        [FromQuery] DateTime? deliveryDate,
        [FromQuery] DateTime? createdFrom,
        [FromQuery] DateTime? createdTo,
        [FromQuery] DateTime? deliveryFrom,
        [FromQuery] DateTime? deliveryTo,
        [FromQuery] DateTime? updatedFrom,
        [FromQuery] DateTime? updatedTo,
        [FromQuery] string? deliveryType,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Loading orders list Status={Status} Keyword={Keyword} CreatedFrom={CreatedFrom} CreatedTo={CreatedTo} DeliveryFrom={DeliveryFrom} DeliveryTo={DeliveryTo} UpdatedFrom={UpdatedFrom} UpdatedTo={UpdatedTo} DeliveryType={DeliveryType}",
            status,
            keyword,
            createdFrom,
            createdTo,
            deliveryFrom,
            deliveryTo,
            updatedFrom,
            updatedTo,
            deliveryType);

        var orders = await orderService.GetAllAsync(
            new OrderListQuery(
                keyword,
                status,
                createdDate,
                deliveryDate,
                createdFrom,
                createdTo,
                deliveryFrom,
                deliveryTo,
                updatedFrom,
                updatedTo,
                deliveryType),
            cancellationToken);
        logger.LogInformation("Loaded orders list Count={OrderCount}", orders.Count);
        return Ok(orders);
    }

    [HttpGet("paged")]
    public async Task<ActionResult<PagedResponse<OrderListResponse>>> GetPage(
        [FromQuery] string? keyword,
        [FromQuery] string? status,
        [FromQuery] DateTime? createdDate,
        [FromQuery] DateTime? deliveryDate,
        [FromQuery] DateTime? createdFrom,
        [FromQuery] DateTime? createdTo,
        [FromQuery] DateTime? deliveryFrom,
        [FromQuery] DateTime? deliveryTo,
        [FromQuery] DateTime? updatedFrom,
        [FromQuery] DateTime? updatedTo,
        [FromQuery] string? deliveryType,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Loading orders page Status={Status} Keyword={Keyword} DeliveryType={DeliveryType} Page={Page} PageSize={PageSize}",
            status,
            keyword,
            deliveryType,
            page,
            pageSize);

        var orders = await orderService.GetPageAsync(
            new OrderListQuery(
                keyword,
                status,
                createdDate,
                deliveryDate,
                createdFrom,
                createdTo,
                deliveryFrom,
                deliveryTo,
                updatedFrom,
                updatedTo,
                deliveryType),
            page,
            pageSize,
            cancellationToken);
        logger.LogInformation(
            "Loaded orders page Count={OrderCount} Total={Total}",
            orders.Items.Count,
            orders.Total);
        return Ok(orders);
    }

    [AllowAnonymous]
    [HttpPost("public-request")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<PublicOrderSubmissionResponse>> CreatePublicRequest(
        [FromForm] PublicOrderRequest request,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Creating public order request Source={OrderSource} CustomerName={CustomerName} DepositAmount={DepositAmount} ImageCount={ImageCount}",
            request.OrderSource,
            request.CustomerName,
            request.DepositAmount,
            request.ReferenceImages.Count);

        var result = await orderService.CreatePublicRequestAsync(
            new PublicOrderRequestData(
                request.OrderSource,
                request.CustomerName,
                request.CustomerPhone,
                request.DeliveryTime,
                request.Note,
                request.DepositAmount,
                MapFiles(request.ReferenceImages)),
            cancellationToken);
        if (!result.IsSuccess)
        {
            return BadRequest(result.ErrorMessage);
        }

        var response = result.Value!;
        logger.LogInformation(
            "Created public order request OrderId={OrderId} OrderCode={OrderCode} Status={Status}",
            response.Id,
            response.OrderCode,
            response.Status);
        return Ok(response);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDetailResponse>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        logger.LogInformation("Loading order detail OrderId={OrderId}", id);
        var result = await orderService.GetByIdAsync(id, cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            logger.LogWarning("Order detail not found OrderId={OrderId}", id);
            return NotFound();
        }

        logger.LogInformation(
            "Loaded order detail OrderId={OrderId} Status={Status}",
            result.Value!.Id,
            result.Value.Status);
        return Ok(result.Value);
    }

    [HttpPost("import-preview")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> ImportPreview(
        [FromForm] OrderImportPreviewRequest request,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Starting order import preview FileName={FileName} FileSize={FileSize}",
            request.File.FileName,
            request.File.Length);

        await using var stream = request.File.OpenReadStream();
        var result = await orderService.PreviewImportAsync(
            new OrderImportFile(request.File.FileName, request.File.Length, stream),
            cancellationToken);
        if (result.Success)
        {
            logger.LogInformation(
                "Order import preview succeeded FileName={FileName} RowCount={RowCount}",
                request.File.FileName,
                result.Preview?.Rows.Count ?? 0);
            return Ok(result.Preview);
        }

        if (result.ErrorFileBytes is not null)
        {
            logger.LogWarning(
                "Order import preview returned error workbook FileName={FileName} ErrorFileName={ErrorFileName} ErrorMessage={ErrorMessage}",
                request.File.FileName,
                result.ErrorFileName,
                result.ErrorMessage);
            return File(result.ErrorFileBytes, result.ContentType, result.ErrorFileName);
        }

        logger.LogWarning(
            "Order import preview failed without workbook FileName={FileName} ErrorMessage={ErrorMessage}",
            request.File.FileName,
            result.ErrorMessage);
        return BadRequest(result.ErrorMessage ?? "Không preview được file import.");
    }

    [HttpPost("import")]
    public async Task<ActionResult<ImportOrdersResponse>> Import(
        [FromBody] ImportOrdersRequest request,
        CancellationToken cancellationToken)
    {
        logger.LogInformation("Starting order import RowCount={RowCount}", request.Rows.Count);
        var result = await orderService.ImportAsync(
            request,
            GetActor(),
            cancellationToken);
        if (result.Status == ApplicationResultStatus.ValidationError)
        {
            logger.LogWarning(
                "Order import validation failed Error={Error}",
                result.ErrorMessage);
            return BadRequest(result.ErrorMessage);
        }

        logger.LogInformation(
            "Completed order import ImportedCount={ImportedCount}",
            result.Value!.ImportedCount);
        return Ok(result.Value);
    }

    [HttpPost("{id:int}/completion-payment-adjustments")]
    public async Task<ActionResult<OrderCompletionPaymentAdjustmentRequestResponse>>
        CreateCompletionPaymentAdjustmentRequest(
            int id,
            [FromBody] CreateOrderCompletionPaymentAdjustmentRequest request,
            CancellationToken cancellationToken)
    {
        var result = await orderService.CreateAdjustmentAsync(
            id,
            request,
            GetActor(),
            cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            logger.LogWarning(
                "Completion payment adjustment request target not found OrderId={OrderId}",
                id);
            return NotFound();
        }

        if (result.Status == ApplicationResultStatus.ValidationError)
        {
            return BadRequest(result.ErrorMessage);
        }

        logger.LogInformation(
            "Created completion payment adjustment request OrderId={OrderId} RequestId={RequestId} OriginalAmount={OriginalAmount} RequestedAmount={RequestedAmount}",
            id,
            result.Value!.Id,
            result.Value.OriginalCompletionPaymentAmount,
            result.Value.RequestedCompletionPaymentAmount);
        return Ok(result.Value);
    }

    [HttpPatch("{id:int}/completion-payment-adjustments/{requestId:int}/approve")]
    public async Task<ActionResult<OrderDetailResponse>> ApproveCompletionPaymentAdjustmentRequest(
        int id,
        int requestId,
        CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Admin"))
        {
            return Forbid();
        }

        var result = await orderService.ApproveAdjustmentAsync(
            id,
            requestId,
            GetActor(),
            cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == ApplicationResultStatus.ValidationError)
        {
            return BadRequest(result.ErrorMessage);
        }

        logger.LogInformation(
            "Approved completion payment adjustment request OrderId={OrderId} RequestId={RequestId} NewCompletionPaymentAmount={CompletionPaymentAmount} NewTotalPaidAmount={TotalPaidAmount}",
            id,
            requestId,
            result.Value!.CompletionPaymentAmount,
            result.Value.TotalPaidAmount);
        return Ok(result.Value);
    }

    [HttpPatch("{id:int}/completion-payment-adjustments/{requestId:int}/reject")]
    public async Task<ActionResult<OrderDetailResponse>> RejectCompletionPaymentAdjustmentRequest(
        int id,
        int requestId,
        CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Admin"))
        {
            return Forbid();
        }

        var result = await orderService.RejectAdjustmentAsync(
            id,
            requestId,
            GetActor(),
            cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == ApplicationResultStatus.ValidationError)
        {
            return BadRequest(result.ErrorMessage);
        }

        logger.LogInformation(
            "Rejected completion payment adjustment request OrderId={OrderId} RequestId={RequestId}",
            id,
            requestId);
        return Ok(result.Value);
    }

    [HttpPost]
    public async Task<ActionResult<OrderDetailResponse>> Create(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Creating order Source={OrderSource} CustomerName={CustomerName} ItemCount={ItemCount} DepositAmount={DepositAmount}",
            request.OrderSource,
            request.CustomerName,
            request.Items.Count,
            request.DepositAmount);

        var result = await orderService.CreateAsync(
            request,
            GetActor(),
            cancellationToken);
        if (result.Status == ApplicationResultStatus.ValidationError)
        {
            return BadRequest(result.ErrorMessage);
        }

        var order = result.Value!;
        logger.LogInformation(
            "Created order OrderId={OrderId} OrderCode={OrderCode} TotalAmount={TotalAmount}",
            order.Id,
            order.OrderCode,
            order.TotalAmount);
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<OrderDetailResponse>> Update(
        int id,
        [FromBody] UpdateOrderRequest request,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Updating order OrderId={OrderId} RequestedStatus={RequestedStatus} ItemCount={ItemCount} DepositAmount={DepositAmount}",
            id,
            request.Status,
            request.Items.Count,
            request.DepositAmount);

        var result = await orderService.UpdateAsync(
            id,
            request,
            GetActor(),
            cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == ApplicationResultStatus.ValidationError)
        {
            return BadRequest(result.ErrorMessage);
        }

        logger.LogInformation(
            "Updated order OrderId={OrderId} Status={Status} TotalAmount={TotalAmount} TotalPaidAmount={TotalPaidAmount}",
            result.Value!.Id,
            result.Value.Status,
            result.Value.TotalAmount,
            result.Value.TotalPaidAmount);
        return Ok(result.Value);
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<OrderDetailResponse>> UpdateStatus(
        int id,
        [FromBody] UpdateOrderStatusRequest request,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Updating order status OrderId={OrderId} RequestedStatus={RequestedStatus} CompletionPaymentAmount={CompletionPaymentAmount}",
            id,
            request.Status,
            request.CompletionPaymentAmount);

        var result = await orderService.UpdateStatusAsync(
            id,
            request,
            GetActor(),
            cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == ApplicationResultStatus.ValidationError)
        {
            return BadRequest(result.ErrorMessage);
        }

        logger.LogInformation(
            "Updated order status OrderId={OrderId} OldStatus={OldStatus} NewStatus={NewStatus} TotalPaidAmount={TotalPaidAmount}",
            result.Value!.Order.Id,
            result.Value.OldStatus,
            result.Value.Order.Status,
            result.Value.Order.TotalPaidAmount);
        return Ok(result.Value.Order);
    }

    [HttpDelete("{id:int}")]
    [PermissionAuthorize("orders-delete")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        logger.LogInformation("Deleting order OrderId={OrderId}", id);
        var result = await orderService.DeleteAsync(id, cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            return NotFound();
        }

        logger.LogInformation(
            "Deleted order OrderId={OrderId} OrderCode={OrderCode}",
            id,
            result.Value);
        return NoContent();
    }

    [HttpPost("{id:int}/images")]
    public async Task<ActionResult<IEnumerable<OrderImageResponse>>> UploadImages(
        int id,
        [FromForm] List<IFormFile> files,
        [FromForm] string imageType = "REFERENCE",
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Uploading order images OrderId={OrderId} ImageType={ImageType} FileCount={FileCount} TotalBytes={TotalBytes}",
            id,
            imageType,
            files.Count,
            files.Sum(x => x.Length));

        var result = await orderService.UploadImagesAsync(
            id,
            MapFiles(files),
            imageType,
            GetActor(),
            cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == ApplicationResultStatus.ValidationError)
        {
            return BadRequest(result.ErrorMessage);
        }

        logger.LogInformation(
            "Uploaded order images OrderId={OrderId} UploadedCount={UploadedCount}",
            id,
            result.Value!.Count);
        return Ok(result.Value);
    }

    [HttpDelete("{id:int}/images/{imageId:int}")]
    public async Task<IActionResult> DeleteImage(
        int id,
        int imageId,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Deleting order image OrderId={OrderId} ImageId={ImageId}",
            id,
            imageId);
        var result = await orderService.DeleteImageAsync(
            id,
            imageId,
            GetActor(),
            cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            return NotFound();
        }

        logger.LogInformation(
            "Deleted order image OrderId={OrderId} ImageId={ImageId} ImageUrl={ImageUrl}",
            id,
            imageId,
            result.Value);
        return NoContent();
    }

    private string GetActor()
    {
        return User.FindFirstValue(ClaimTypes.Name) ?? "system";
    }

    private static IReadOnlyList<UploadedFile> MapFiles(IEnumerable<IFormFile> files)
    {
        return files
            .Select(file => new UploadedFile(
                file.FileName,
                file.Length,
                file.OpenReadStream))
            .ToList();
    }

}
