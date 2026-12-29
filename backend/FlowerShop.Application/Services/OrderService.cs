using System.Text.RegularExpressions;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using FlowerShop.Application.Repositories;
using FlowerShop.Domain.Entities;

namespace FlowerShop.Application.Services;

public sealed class OrderService(
    IOrderRepository orderRepository,
    ICustomerRepository customerRepository,
    IProductRepository productRepository,
    IOrderCodeService orderCodeService,
    IOrderImportService orderImportService,
    IImageProcessingService imageProcessingService,
    IWebPushService webPushService,
    IInventoryRepository inventoryRepository,
    IInventoryTransactionRunner inventoryTransactions,
    InventorySettings inventorySettings) : IOrderService
{
    private const string PendingApprovalStatus = "PENDING_APPROVAL";
    private const string PublicOrderDefaultAddress = "Xem ghi chú";
    private const string PublicOrderDefaultProductName = "Hoa theo yêu cầu";
    private const int MaxOrderCodeSaveAttempts = 5;
    private const int MaxPageSize = 100;

    private static readonly Regex PhoneRegex =
        new(@"^(0|\+84)[0-9]{9,10}$", RegexOptions.Compiled);

    private static readonly HashSet<string> ValidStatuses =
    [
        PendingApprovalStatus,
        "CREATED",
        "PROCESSING",
        "DELIVERED",
        "COMPLETED",
        "CANCELLED"
    ];

    private static readonly HashSet<string> ValidOrderSources =
    [
        "ZALO",
        "INSTAGRAM",
        "TIKTOK",
        "WALK_IN",
        "OTHER"
    ];

    private static readonly HashSet<string> ValidDeliveryTypes =
    [
        "PROVINCE_SHIPPING",
        "INNER_CITY_SHIPPING",
        "STORE_PICKUP"
    ];

    public async Task<IReadOnlyList<OrderListResponse>> GetAllAsync(
        OrderListQuery query,
        CancellationToken cancellationToken = default)
    {
        var orders = await orderRepository.GetAllAsync(
            new OrderQuery(
                query.Keyword,
                query.Status,
                query.CreatedDate,
                query.DeliveryDate,
                query.CreatedFrom,
                query.CreatedTo,
                query.DeliveryFrom,
                query.DeliveryTo,
                query.UpdatedFrom,
                query.UpdatedTo,
                query.DeliveryType),
            cancellationToken);

        var productImages = await productRepository.GetPrimaryImagePreviewMapAsync(
            orders.SelectMany(x => x.Items).Select(x => x.ProductId),
            cancellationToken);

        return orders.Select(order => MapOrderList(order, productImages)).ToList();
    }

    public async Task<PagedResponse<OrderListResponse>> GetPageAsync(
        OrderListQuery query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var normalizedPage = Math.Max(page, 1);
        var normalizedPageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var result = await orderRepository.GetPageAsync(
            new OrderQuery(
                query.Keyword,
                query.Status,
                query.CreatedDate,
                query.DeliveryDate,
                query.CreatedFrom,
                query.CreatedTo,
                query.DeliveryFrom,
                query.DeliveryTo,
                query.UpdatedFrom,
                query.UpdatedTo,
                query.DeliveryType),
            normalizedPage,
            normalizedPageSize,
            cancellationToken);

        var productImages = await productRepository.GetPrimaryImagePreviewMapAsync(
            result.Items.SelectMany(x => x.Items).Select(x => x.ProductId),
            cancellationToken);

        return new PagedResponse<OrderListResponse>(
            result.Items.Select(order => MapOrderList(order, productImages)).ToList(),
            result.Total,
            normalizedPage,
            normalizedPageSize);
    }

    public async Task<ApplicationResult<OrderDetailResponse>> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetDetailAsync(id, false, cancellationToken);
        if (order is null)
        {
            return ApplicationResult<OrderDetailResponse>.NotFound();
        }

        return ApplicationResult<OrderDetailResponse>.Success(
            await MapOrderDetailAsync(order, cancellationToken));
    }

    public async Task<ApplicationResult<PublicOrderSubmissionResponse>> CreatePublicRequestAsync(
        PublicOrderRequestData request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerName))
        {
            return ApplicationResult<PublicOrderSubmissionResponse>.ValidationError(
                "Tên tài khoản liên hệ là bắt buộc.");
        }

        if (!string.IsNullOrWhiteSpace(request.CustomerPhone) &&
            !PhoneRegex.IsMatch(request.CustomerPhone.Trim()))
        {
            return ApplicationResult<PublicOrderSubmissionResponse>.ValidationError(
                "Số điện thoại không hợp lệ.");
        }

        if (request.DepositAmount < 0)
        {
            return ApplicationResult<PublicOrderSubmissionResponse>.ValidationError(
                "Số tiền đã cọc không được âm.");
        }

        if (!request.DeliveryTime.HasValue)
        {
            return ApplicationResult<PublicOrderSubmissionResponse>.ValidationError(
                "Thời gian giao hàng là bắt buộc.");
        }

        var now = DateTime.UtcNow;
        var order = await SaveNewOrderWithRetryAsync(
            orderCode => new Order
            {
                OrderCode = orderCode,
                OrderSource = NormalizePublicOrderSource(request.OrderSource),
                CustomerName = request.CustomerName.Trim(),
                CustomerPhone = request.CustomerPhone?.Trim(),
                CustomerAddress = PublicOrderDefaultAddress,
                DeliveryTime = request.DeliveryTime,
                Status = PendingApprovalStatus,
                TotalAmount = 0,
                DepositAmount = request.DepositAmount,
                DepositPaymentMethod = "CASH",
                CompletionPaymentAmount = null,
                CompletionPaymentMethod = null,
                TotalPaidAmount = request.DepositAmount,
                Note = BuildPublicOrderNote(request.Note),
                CreatedAt = now,
                UpdatedAt = now,
                Items =
                [
                    new OrderItem
                    {
                        ProductName = PublicOrderDefaultProductName,
                        Quantity = 1,
                        UnitPrice = 0,
                        Amount = 0
                    }
                ]
            },
            cancellationToken: cancellationToken);

        var uploadedImages = request.ReferenceImages.Where(file => file.Length > 0).ToList();
        if (uploadedImages.Count > 0)
        {
            var images = new List<OrderImage>();
            foreach (var file in uploadedImages)
            {
                var processed = await imageProcessingService.ProcessUploadAsync(
                    file,
                    "orders",
                    cancellationToken);
                images.Add(new OrderImage
                {
                    OrderId = order.Id,
                    ImageType = "REFERENCE",
                    ImageUrl = processed.ImageUrl,
                    ThumbnailUrl = processed.ThumbnailUrl,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await orderRepository.AddImagesAsync(images, cancellationToken);
            await AddLogAsync(
                order.Id,
                "Thêm ảnh đơn hàng",
                null,
                $"{images.Count} ảnh",
                "customer-form",
                cancellationToken);
        }

        await AddLogAsync(
            order.Id,
            "Đơn được tạo",
            null,
            PendingApprovalStatus,
            "customer-form",
            cancellationToken);
        await AddLogAsync(
            order.Id,
            "Khách gửi form đặt hàng",
            null,
            order.OrderSource,
            "customer-form",
            cancellationToken);
        await orderRepository.SaveChangesAsync(cancellationToken);
        await webPushService.NotifyNewOrderAsync(
            order.Id,
            order.OrderCode,
            order.CustomerName,
            order.Status);

        return ApplicationResult<PublicOrderSubmissionResponse>.Success(
            new PublicOrderSubmissionResponse(order.Id, order.OrderCode, order.Status));
    }

    public Task<OrderImportPreviewResult> PreviewImportAsync(
        OrderImportFile file,
        CancellationToken cancellationToken = default)
    {
        return orderImportService.PreviewAsync(file);
    }

    public async Task<ApplicationResult<ImportOrdersResponse>> ImportAsync(
        ImportOrdersRequest request,
        string actor,
        CancellationToken cancellationToken = default)
    {
        if (request.Rows.Count == 0)
        {
            return ApplicationResult<ImportOrdersResponse>.ValidationError(
                "Không có dòng dữ liệu để import.");
        }

        foreach (var row in request.Rows)
        {
            var validationError = ValidateImportRow(row);
            if (validationError is not null)
            {
                return ApplicationResult<ImportOrdersResponse>.ValidationError(
                    $"Dòng {row.RowNumber}: {validationError}");
            }

            var order = await SaveNewOrderWithRetryAsync(
                orderCode => new Order
                {
                    OrderCode = orderCode,
                    OrderSource = NormalizeOrderSource(row.OrderSource),
                    CustomerName = row.CustomerName.Trim(),
                    CustomerPhone = null,
                    CustomerAddress = row.CustomerAddress.Trim(),
                    DeliveryTime = row.DeliveryTime,
                    Status = row.Status,
                    TotalAmount = row.TotalAmount,
                    DepositAmount = row.DepositAmount,
                    DepositPaymentMethod = NormalizePaymentMethod(row.DepositPaymentMethod),
                    CompletionPaymentAmount = row.Status == "COMPLETED"
                        ? row.CompletionPaymentAmount
                        : null,
                    CompletionPaymentMethod =
                        row.Status == "COMPLETED" && row.CompletionPaymentAmount > 0
                            ? NormalizePaymentMethod(row.CompletionPaymentMethod)
                            : null,
                    TotalPaidAmount = row.TotalPaidAmount,
                    Note = row.Note?.Trim(),
                    CreatedAt = row.CreatedAt,
                    UpdatedAt = row.Status == "COMPLETED"
                        ? row.DeliveryTime ?? row.CreatedAt
                        : row.CreatedAt,
                    Items =
                    [
                        new OrderItem
                        {
                            ProductName = row.ProductName.Trim(),
                            Quantity = 1,
                            UnitPrice = row.TotalAmount,
                            Amount = row.TotalAmount
                        }
                    ]
                },
                cancellationToken: cancellationToken);

            await AddLogAsync(
                order.Id,
                "Import đơn hàng",
                null,
                $"Dòng {row.RowNumber} - {row.OriginalStatus}".TrimEnd(' ', '-'),
                actor,
                cancellationToken);

            if (order.Status == "COMPLETED" &&
                order.CompletionPaymentAmount.HasValue &&
                order.CompletionPaymentAmount.Value > 0)
            {
                await AddLogAsync(
                    order.Id,
                    "Khách thanh toán nốt",
                    null,
                    BuildCompletionPaymentLog(order),
                    actor,
                    cancellationToken);
            }

            if (order.Status != "CREATED")
            {
                await AddLogAsync(
                    order.Id,
                    "Trạng thái thay đổi",
                    "CREATED",
                    order.Status,
                    actor,
                    cancellationToken);
            }

            await orderRepository.SaveChangesAsync(cancellationToken);
        }

        return ApplicationResult<ImportOrdersResponse>.Success(
            new ImportOrdersResponse(request.Rows.Count));
    }

    public async Task<ApplicationResult<OrderCompletionPaymentAdjustmentRequestResponse>> CreateAdjustmentAsync(
        int orderId,
        CreateOrderCompletionPaymentAdjustmentRequest request,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetWithAdjustmentsAsync(orderId, cancellationToken);
        if (order is null)
        {
            return ApplicationResult<OrderCompletionPaymentAdjustmentRequestResponse>.NotFound();
        }

        if (order.Status != "COMPLETED")
        {
            return ApplicationResult<OrderCompletionPaymentAdjustmentRequestResponse>.ValidationError(
                "Chỉ có thể tạo yêu cầu điều chỉnh cho đơn hàng đã hoàn thành.");
        }

        if (request.RequestedCompletionPaymentAmount < 0)
        {
            return ApplicationResult<OrderCompletionPaymentAdjustmentRequestResponse>.ValidationError(
                "Tiền khách trả nốt điều chỉnh không được âm.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return ApplicationResult<OrderCompletionPaymentAdjustmentRequestResponse>.ValidationError(
                "Lý do điều chỉnh là bắt buộc.");
        }

        var currentAmount = order.CompletionPaymentAmount ?? 0m;
        if (currentAmount == request.RequestedCompletionPaymentAmount)
        {
            return ApplicationResult<OrderCompletionPaymentAdjustmentRequestResponse>.ValidationError(
                "Số tiền điều chỉnh phải khác số tiền hiện tại.");
        }

        if (order.CompletionPaymentAdjustmentRequests.Any(x => x.Status == "PENDING"))
        {
            return ApplicationResult<OrderCompletionPaymentAdjustmentRequestResponse>.ValidationError(
                "Đơn hàng đang có yêu cầu điều chỉnh chờ duyệt.");
        }

        var adjustment = new OrderCompletionPaymentAdjustmentRequest
        {
            OrderId = order.Id,
            OriginalCompletionPaymentAmount = currentAmount,
            RequestedCompletionPaymentAmount = request.RequestedCompletionPaymentAmount,
            Reason = request.Reason.Trim(),
            Status = "PENDING",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = actor
        };

        await orderRepository.AddAdjustmentAsync(adjustment, cancellationToken);
        await AddLogAsync(
            order.Id,
            "Tạo yêu cầu điều chỉnh thanh toán nốt",
            currentAmount.ToString(),
            $"{adjustment.RequestedCompletionPaymentAmount} - {adjustment.Reason}",
            actor,
            cancellationToken);
        await orderRepository.SaveChangesAsync(cancellationToken);

        return ApplicationResult<OrderCompletionPaymentAdjustmentRequestResponse>.Success(
            MapAdjustment(adjustment));
    }

    public Task<ApplicationResult<OrderDetailResponse>> ApproveAdjustmentAsync(
        int orderId,
        int requestId,
        string actor,
        CancellationToken cancellationToken = default)
    {
        return ReviewAdjustmentAsync(orderId, requestId, actor, true, cancellationToken);
    }

    public Task<ApplicationResult<OrderDetailResponse>> RejectAdjustmentAsync(
        int orderId,
        int requestId,
        string actor,
        CancellationToken cancellationToken = default)
    {
        return ReviewAdjustmentAsync(orderId, requestId, actor, false, cancellationToken);
    }

    public async Task<ApplicationResult<OrderDetailResponse>> CreateAsync(
        CreateOrderRequest request,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var result = await RunInventoryTransactionAsync(
            () => CreateCoreAsync(request, actor, cancellationToken), cancellationToken);
        if (result.IsSuccess)
        {
            await webPushService.NotifyNewOrderAsync(
                result.Value!.Id,
                result.Value.OrderCode,
                result.Value.CustomerName,
                result.Value.Status);
        }
        return result;
    }

    private async Task<ApplicationResult<OrderDetailResponse>> CreateCoreAsync(
        CreateOrderRequest request,
        string actor,
        CancellationToken cancellationToken = default)
    {
        if (inventorySettings.Enabled)
        {
            var materialsError = ValidateMaterials(request.Materials, request.NoMaterials, required: true);
            if (materialsError is not null)
                return ApplicationResult<OrderDetailResponse>.ValidationError(materialsError);
        }
        if (request.Items.Count == 0)
        {
            return ApplicationResult<OrderDetailResponse>.ValidationError(
                "Đơn hàng phải có ít nhất một sản phẩm.");
        }

        var validationError = ValidateOrder(
            request.CustomerName,
            request.CustomerPhone,
            request.CustomerAddress,
            request.DepositAmount,
            request.Items);
        if (validationError is not null)
        {
            return ApplicationResult<OrderDetailResponse>.ValidationError(validationError);
        }

        if (!TryNormalizeDeliveryType(request.DeliveryType, out var deliveryType))
        {
            return ApplicationResult<OrderDetailResponse>.ValidationError(
                "Hình thức giao hàng không hợp lệ.");
        }

        var now = DateTime.UtcNow;
        var items = request.Items.Select(MapOrderItem).ToList();
        var order = await SaveNewOrderWithRetryAsync(
            orderCode => new Order
            {
                OrderCode = orderCode,
                OrderSource = NormalizeOrderSource(request.OrderSource),
                DeliveryType = deliveryType,
                CustomerName = request.CustomerName.Trim(),
                CustomerPhone = request.CustomerPhone?.Trim(),
                CustomerAddress = request.CustomerAddress?.Trim(),
                DeliveryTime = request.DeliveryTime,
                Status = "CREATED",
                IsInventoryTracked = inventorySettings.Enabled,
                TotalAmount = items.Sum(x => x.Amount),
                DepositAmount = request.DepositAmount,
                DepositPaymentMethod = NormalizePaymentMethod(request.DepositPaymentMethod),
                TotalPaidAmount = request.DepositAmount,
                Note = request.Note?.Trim(),
                CreatedAt = now,
                UpdatedAt = now,
                Items = items
            },
            order => UpsertCustomerAsync(
                order.CustomerName,
                order.CustomerPhone,
                order.CustomerAddress,
                cancellationToken),
            cancellationToken);

        if (order.IsInventoryTracked)
        {
            var reservationError = await inventoryRepository.SetReservationAsync(
                order,
                request.NoMaterials ? [] : request.Materials!,
                cancellationToken);
            if (reservationError is not null) throw new InventoryValidationException(reservationError);
        }

        await AddLogAsync(
            order.Id,
            "Đơn được tạo",
            null,
            order.Status,
            actor,
            cancellationToken);
        await orderRepository.SaveChangesAsync(cancellationToken);
        var detail = await orderRepository.GetDetailAsync(order.Id, false, cancellationToken);
        detail!.CompletionPaymentAdjustmentRequests = [];
        return ApplicationResult<OrderDetailResponse>.Success(
            await MapOrderDetailAsync(detail, cancellationToken));
    }

    public Task<ApplicationResult<OrderDetailResponse>> UpdateAsync(
        int id,
        UpdateOrderRequest request,
        string actor,
        CancellationToken cancellationToken = default) =>
        RunInventoryTransactionAsync(() => UpdateCoreAsync(id, request, actor, cancellationToken), cancellationToken);

    private async Task<ApplicationResult<OrderDetailResponse>> UpdateCoreAsync(
        int id,
        UpdateOrderRequest request,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetForUpdateAsync(id, cancellationToken);
        if (order is null)
        {
            return ApplicationResult<OrderDetailResponse>.NotFound();
        }

        var oldStatus = order.Status;
        if (oldStatus == "COMPLETED")
        {
            return ApplicationResult<OrderDetailResponse>.ValidationError(
                "Đơn hàng đã hoàn thành và không thể chỉnh sửa.");
        }

        if (!ValidStatuses.Contains(request.Status))
        {
            return ApplicationResult<OrderDetailResponse>.ValidationError(
                "Trạng thái đơn hàng không hợp lệ.");
        }

        var validationError = ValidateOrder(
            request.CustomerName,
            request.CustomerPhone,
            request.CustomerAddress,
            request.DepositAmount,
            request.Items);
        if (validationError is not null)
        {
            return ApplicationResult<OrderDetailResponse>.ValidationError(validationError);
        }

        if (!TryNormalizeDeliveryType(request.DeliveryType, out var deliveryType))
        {
            return ApplicationResult<OrderDetailResponse>.ValidationError(
                "Hình thức giao hàng không hợp lệ.");
        }

        var items = request.Items.Select(MapOrderItem).ToList();
        var itemsChanged = order.Items.Count != request.Items.Count ||
            order.Items.Zip(request.Items).Any(pair =>
                pair.First.ProductId != pair.Second.ProductId ||
                pair.First.ProductName != pair.Second.ProductName ||
                pair.First.Quantity != pair.Second.Quantity);
        orderRepository.ReplaceItems(order, items);

        var oldDeliveryType = order.DeliveryType;
        // A null/blank request value keeps the current label so older cached PWA clients
        // that do not send the field cannot accidentally erase it.
        if (deliveryType is not null)
        {
            order.DeliveryType = deliveryType;
        }

        order.OrderSource = NormalizeOrderSource(request.OrderSource);
        order.CustomerName = request.CustomerName.Trim();
        order.CustomerPhone = request.CustomerPhone?.Trim();
        order.CustomerAddress = request.CustomerAddress?.Trim();
        order.DeliveryTime = request.DeliveryTime;
        order.Note = request.Note?.Trim();
        order.DepositAmount = request.DepositAmount;
        order.DepositPaymentMethod = NormalizePaymentMethod(request.DepositPaymentMethod);
        order.TotalAmount = items.Sum(x => x.Amount);
        order.TotalPaidAmount = request.DepositAmount + (order.CompletionPaymentAmount ?? 0);
        order.Status = request.Status;
        order.UpdatedAt = DateTime.UtcNow;

        var completionError = ApplyCompletionPayment(
            order,
            oldStatus,
            request.CompletionPaymentAmount,
            request.CompletionPaymentMethod);
        if (completionError is not null)
        {
            return ApplicationResult<OrderDetailResponse>.ValidationError(completionError);
        }

        var inventoryError = await ApplyOrderInventoryAsync(
            order,
            oldStatus,
            request.Status,
            request.Materials,
            request.NoMaterials,
            itemsChanged,
            actor,
            cancellationToken);
        if (inventoryError is not null)
            return ApplicationResult<OrderDetailResponse>.ValidationError(inventoryError);

        await UpsertCustomerAsync(
            order.CustomerName,
            order.CustomerPhone,
            order.CustomerAddress,
            cancellationToken);
        await AddLogAsync(
            order.Id,
            "Đơn được cập nhật",
            null,
            $"Tổng tiền: {order.TotalAmount}",
            actor,
            cancellationToken);

        if (request.CompletionPaymentAmount.HasValue &&
            request.CompletionPaymentAmount.Value > 0)
        {
            await AddLogAsync(
                order.Id,
                "Khách thanh toán nốt",
                null,
                BuildCompletionPaymentLog(order),
                actor,
                cancellationToken);
        }

        if (oldStatus != request.Status)
        {
            await AddLogAsync(
                order.Id,
                "Trạng thái thay đổi",
                oldStatus,
                request.Status,
                actor,
                cancellationToken);
        }

        if (oldDeliveryType != order.DeliveryType)
        {
            await AddLogAsync(
                order.Id,
                "Hình thức giao hàng thay đổi",
                oldDeliveryType,
                order.DeliveryType,
                actor,
                cancellationToken);
        }

        await orderRepository.SaveChangesAsync(cancellationToken);
        var detail = await orderRepository.GetDetailAsync(order.Id, false, cancellationToken);
        detail!.CompletionPaymentAdjustmentRequests = [];
        return ApplicationResult<OrderDetailResponse>.Success(
            await MapOrderDetailAsync(detail, cancellationToken));
    }

    public Task<ApplicationResult<OrderStatusUpdateServiceResult>> UpdateStatusAsync(
        int id,
        UpdateOrderStatusRequest request,
        string actor,
        CancellationToken cancellationToken = default) =>
        RunInventoryTransactionAsync(() => UpdateStatusCoreAsync(id, request, actor, cancellationToken), cancellationToken);

    private async Task<ApplicationResult<OrderStatusUpdateServiceResult>> UpdateStatusCoreAsync(
        int id,
        UpdateOrderStatusRequest request,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetLockedAsync(id, cancellationToken);
        if (order is null)
        {
            return ApplicationResult<OrderStatusUpdateServiceResult>.NotFound();
        }

        var oldStatus = order.Status;
        if (oldStatus == "COMPLETED")
        {
            return ApplicationResult<OrderStatusUpdateServiceResult>.ValidationError(
                "Đơn hàng đã hoàn thành và không thể chỉnh sửa.");
        }

        if (!ValidStatuses.Contains(request.Status))
        {
            return ApplicationResult<OrderStatusUpdateServiceResult>.ValidationError(
                "Trạng thái đơn hàng không hợp lệ.");
        }

        order.Status = request.Status;
        order.UpdatedAt = DateTime.UtcNow;
        var completionError = ApplyCompletionPayment(
            order,
            oldStatus,
            request.CompletionPaymentAmount,
            request.CompletionPaymentMethod);
        if (completionError is not null)
        {
            return ApplicationResult<OrderStatusUpdateServiceResult>.ValidationError(completionError);
        }

        var inventoryError = await ApplyOrderInventoryAsync(
            order,
            oldStatus,
            request.Status,
            request.Materials,
            request.NoMaterials,
            false,
            actor,
            cancellationToken);
        if (inventoryError is not null)
            return ApplicationResult<OrderStatusUpdateServiceResult>.ValidationError(inventoryError);

        if (request.CompletionPaymentAmount.HasValue &&
            request.CompletionPaymentAmount.Value > 0)
        {
            await AddLogAsync(
                order.Id,
                "Khách thanh toán nốt",
                null,
                BuildCompletionPaymentLog(order),
                actor,
                cancellationToken);
        }

        await AddLogAsync(
            order.Id,
            "Trạng thái thay đổi",
            oldStatus,
            request.Status,
            actor,
            cancellationToken);
        await orderRepository.SaveChangesAsync(cancellationToken);

        var detail = await orderRepository.GetDetailAsync(order.Id, false, cancellationToken);
        detail!.CompletionPaymentAdjustmentRequests = [];
        var response = await MapOrderDetailAsync(detail, cancellationToken);
        return ApplicationResult<OrderStatusUpdateServiceResult>.Success(
            new OrderStatusUpdateServiceResult(oldStatus, response));
    }

    public Task<ApplicationResult<string>> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        RunInventoryTransactionAsync(() => DeleteCoreAsync(id, cancellationToken), cancellationToken);

    private async Task<ApplicationResult<string>> DeleteCoreAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetLockedAsync(id, cancellationToken);
        if (order is null)
        {
            return ApplicationResult<string>.NotFound();
        }

        if (order.IsInventoryTracked)
            await inventoryRepository.ReleaseReservationAsync(order, cancellationToken);
        await orderRepository.DeleteAsync(order, cancellationToken);
        return ApplicationResult<string>.Success(order.OrderCode);
    }

    public async Task<ApplicationResult<IReadOnlyList<OrderImageResponse>>> UploadImagesAsync(
        int id,
        IReadOnlyList<UploadedFile> files,
        string imageType,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(id, cancellationToken);
        if (order is null)
        {
            return ApplicationResult<IReadOnlyList<OrderImageResponse>>.NotFound();
        }

        if (files.Count == 0)
        {
            return ApplicationResult<IReadOnlyList<OrderImageResponse>>.ValidationError(
                "Chưa chọn ảnh để tải lên.");
        }

        var images = new List<OrderImage>();
        foreach (var file in files)
        {
            var processed = await imageProcessingService.ProcessUploadAsync(
                file,
                "orders",
                cancellationToken);
            images.Add(new OrderImage
            {
                OrderId = id,
                ImageType = imageType,
                ImageUrl = processed.ImageUrl,
                ThumbnailUrl = processed.ThumbnailUrl,
                CreatedAt = DateTime.UtcNow
            });
        }

        await orderRepository.AddImagesAsync(images, cancellationToken);
        await AddLogAsync(
            id,
            "Thêm ảnh đơn hàng",
            null,
            $"{images.Count} ảnh",
            actor,
            cancellationToken);
        await orderRepository.SaveChangesAsync(cancellationToken);

        return ApplicationResult<IReadOnlyList<OrderImageResponse>>.Success(
            images.Select(MapOrderImage).ToList());
    }

    public async Task<ApplicationResult<string>> DeleteImageAsync(
        int id,
        int imageId,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var image = await orderRepository.GetImageAsync(id, imageId, cancellationToken);
        if (image is null)
        {
            return ApplicationResult<string>.NotFound();
        }

        await orderRepository.DeleteImageAsync(image, cancellationToken);
        await AddLogAsync(
            id,
            "Xóa ảnh đơn hàng",
            image.ImageUrl,
            null,
            actor,
            cancellationToken);
        await orderRepository.SaveChangesAsync(cancellationToken);
        return ApplicationResult<string>.Success(image.ImageUrl);
    }

    private async Task<ApplicationResult<OrderDetailResponse>> ReviewAdjustmentAsync(
        int orderId,
        int requestId,
        string actor,
        bool approve,
        CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetDetailAsync(orderId, true, cancellationToken);
        if (order is null)
        {
            return ApplicationResult<OrderDetailResponse>.NotFound();
        }

        var adjustment = order.CompletionPaymentAdjustmentRequests.FirstOrDefault(
            x => x.Id == requestId);
        if (adjustment is null)
        {
            return ApplicationResult<OrderDetailResponse>.NotFound();
        }

        if (order.Status != "COMPLETED")
        {
            return ApplicationResult<OrderDetailResponse>.ValidationError(
                approve
                    ? "Chỉ có thể duyệt điều chỉnh cho đơn hàng đã hoàn thành."
                    : "Chỉ có thể từ chối điều chỉnh cho đơn hàng đã hoàn thành.");
        }

        if (adjustment.Status != "PENDING")
        {
            return ApplicationResult<OrderDetailResponse>.ValidationError(
                "Yêu cầu điều chỉnh đã được xử lý.");
        }

        adjustment.Status = approve ? "APPROVED" : "REJECTED";
        adjustment.ReviewedAt = DateTime.UtcNow;
        adjustment.ReviewedBy = actor;
        order.UpdatedAt = DateTime.UtcNow;

        if (approve)
        {
            order.CompletionPaymentAmount = adjustment.RequestedCompletionPaymentAmount;
            order.TotalPaidAmount =
                order.DepositAmount + adjustment.RequestedCompletionPaymentAmount;
        }

        await AddLogAsync(
            order.Id,
            approve
                ? "Duyệt điều chỉnh thanh toán nốt"
                : "Từ chối điều chỉnh thanh toán nốt",
            adjustment.OriginalCompletionPaymentAmount.ToString(),
            adjustment.RequestedCompletionPaymentAmount.ToString(),
            actor,
            cancellationToken);
        await orderRepository.SaveChangesAsync(cancellationToken);

        var detail = await orderRepository.GetDetailAsync(order.Id, false, cancellationToken);
        return ApplicationResult<OrderDetailResponse>.Success(
            await MapOrderDetailAsync(detail!, cancellationToken));
    }

    private async Task<Order> SaveNewOrderWithRetryAsync(
        Func<string, Order> orderFactory,
        Func<Order, Task>? beforeSave = null,
        CancellationToken cancellationToken = default)
    {
        for (var attempt = 1; attempt <= MaxOrderCodeSaveAttempts; attempt++)
        {
            var orderCode = await orderCodeService.GenerateAsync(cancellationToken);
            var order = orderFactory(orderCode);
            if (beforeSave is not null)
            {
                await beforeSave(order);
            }

            if (await orderRepository.TryAddAsync(
                    order,
                    attempt,
                    MaxOrderCodeSaveAttempts,
                    cancellationToken))
            {
                return order;
            }
        }

        throw new InvalidOperationException(
            "Khong the tao ma don hang duy nhat sau nhieu lan thu.");
    }

    private async Task UpsertCustomerAsync(
        string name,
        string? phone,
        string? address,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return;
        }

        var normalizedPhone = phone.Trim();
        var customer = await customerRepository.GetByPhoneAsync(
            normalizedPhone, cancellationToken);
        if (customer is null)
        {
            customerRepository.Add(new Customer
            {
                FullName = name.Trim(),
                Phone = normalizedPhone,
                Address = address?.Trim(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            return;
        }

        customer.FullName = name.Trim();
        customer.Address = address?.Trim();
        customer.UpdatedAt = DateTime.UtcNow;
    }

    private Task AddLogAsync(
        int orderId,
        string action,
        string? oldValue,
        string? newValue,
        string actor,
        CancellationToken cancellationToken)
    {
        return orderRepository.AddLogAsync(
            new OrderLog
            {
                OrderId = orderId,
                Action = action,
                OldValue = oldValue,
                NewValue = newValue,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = actor
            },
            cancellationToken);
    }

    private async Task<OrderDetailResponse> MapOrderDetailAsync(
        Order order,
        CancellationToken cancellationToken)
    {
        var productImages = await productRepository.GetPrimaryImagePreviewMapAsync(
            order.Items.Select(x => x.ProductId),
            cancellationToken);
        var materials = await inventoryRepository.GetOrderMaterialsAsync(order.Id, cancellationToken);
        return MapOrderDetail(order, productImages) with
        {
            IsInventoryTracked = order.IsInventoryTracked,
            Materials = materials.Select(x => new OrderMaterialResponse(
                x.MaterialId,
                x.Material?.Name ?? string.Empty,
                x.Material?.Unit ?? string.Empty,
                x.Quantity,
                x.IsReserved)).ToList()
        };
    }

    private async Task<ApplicationResult<T>> RunInventoryTransactionAsync<T>(
        Func<Task<ApplicationResult<T>>> action,
        CancellationToken cancellationToken)
    {
        try
        {
            return await inventoryTransactions.ExecuteAsync(action, cancellationToken);
        }
        catch (InventoryValidationException exception)
        {
            return ApplicationResult<T>.ValidationError(exception.Message);
        }
    }

    private async Task<string?> ApplyOrderInventoryAsync(
        Order order,
        string oldStatus,
        string newStatus,
        IReadOnlyList<OrderMaterialRequest>? materials,
        bool noMaterials,
        bool itemsChanged,
        string actor,
        CancellationToken cancellationToken)
    {
        if (inventorySettings.Enabled && oldStatus == PendingApprovalStatus && newStatus == "COMPLETED")
            return "Cần duyệt đơn và giữ nguyên liệu trước khi hoàn thành.";
        if (order.IsInventoryTracked && oldStatus == "CANCELLED" && newStatus == "COMPLETED")
            return "Cần mở lại đơn và giữ nguyên liệu trước khi hoàn thành.";
        if (!order.IsInventoryTracked && inventorySettings.Enabled &&
            oldStatus == PendingApprovalStatus && IsActiveInventoryStatus(newStatus))
        {
            var error = ValidateMaterials(materials, noMaterials, required: true);
            if (error is not null) return error;
            order.IsInventoryTracked = true;
        }

        if (!order.IsInventoryTracked) return null;

        if (newStatus == "CANCELLED" || newStatus == PendingApprovalStatus)
        {
            await inventoryRepository.ReleaseReservationAsync(order, cancellationToken);
            return null;
        }

        if (newStatus == "COMPLETED")
        {
            if (oldStatus == PendingApprovalStatus)
                return "Cần duyệt đơn và giữ nguyên liệu trước khi hoàn thành.";
            var error = ValidateMaterials(materials, noMaterials, required: false);
            if (error is not null) return error;
            var actual = noMaterials ? [] : materials;
            error = await inventoryRepository.CompleteOrderAsync(order, actual, actor, cancellationToken);
            if (error is not null) throw new InventoryValidationException(error);
            return null;
        }

        if (!IsActiveInventoryStatus(newStatus)) return null;

        var required = oldStatus is "CANCELLED" or PendingApprovalStatus || itemsChanged;
        var validationError = ValidateMaterials(materials, noMaterials, required);
        if (validationError is not null) return validationError;
        if (materials is not null || noMaterials)
        {
            var reservationError = await inventoryRepository.SetReservationAsync(
                order,
                noMaterials ? [] : materials!,
                cancellationToken);
            if (reservationError is not null) throw new InventoryValidationException(reservationError);
        }
        return null;
    }

    private static bool IsActiveInventoryStatus(string status) =>
        status is "CREATED" or "PROCESSING" or "DELIVERED";

    private static string? ValidateMaterials(
        IReadOnlyList<OrderMaterialRequest>? materials,
        bool noMaterials,
        bool required)
    {
        if (noMaterials && materials is { Count: > 0 })
            return "Không thể vừa chọn không dùng nguyên liệu vừa khai nguyên liệu.";
        if (!noMaterials && materials is { Count: 0 })
            return "Cần khai nguyên liệu hoặc xác nhận đơn không dùng nguyên liệu.";
        if (required && !noMaterials && materials is not { Count: > 0 })
            return "Cần khai nguyên liệu của đơn hoặc xác nhận đơn không dùng nguyên liệu.";
        if (materials is null) return null;
        if (materials.Any(x => x.MaterialId <= 0 || x.Quantity <= 0 ||
                               decimal.Round(x.Quantity, 3) != x.Quantity) ||
            materials.Select(x => x.MaterialId).Distinct().Count() != materials.Count)
            return "Danh sách nguyên liệu của đơn không hợp lệ.";
        return null;
    }

    private static OrderListResponse MapOrderList(
        Order order,
        IReadOnlyDictionary<int, ProductImagePreview> productImages)
    {
        var previewImages = order.Images
            .OrderBy(x => x.Id)
            .Where(x => !string.IsNullOrWhiteSpace(x.ImageUrl))
            .Select(x => x.ImageUrl)
            .Concat(order.Items
                .Where(x => x.ProductId.HasValue && productImages.ContainsKey(x.ProductId.Value))
                .Select(x => productImages[x.ProductId!.Value].ImageUrl))
            .Distinct()
            .Take(4)
            .ToList();

        var previewThumbnails = order.Images
            .OrderBy(x => x.Id)
            .Where(x => !string.IsNullOrWhiteSpace(x.ImageUrl))
            .Select(x => x.ThumbnailUrl ?? x.ImageUrl)
            .Concat(order.Items
                .Where(x => x.ProductId.HasValue && productImages.ContainsKey(x.ProductId.Value))
                .Select(x =>
                {
                    var image = productImages[x.ProductId!.Value];
                    return image.ThumbnailUrl ?? image.ImageUrl;
                }))
            .Distinct()
            .Take(4)
            .ToList();

        return new OrderListResponse(
            order.Id,
            order.OrderCode,
            order.OrderSource,
            order.DeliveryType,
            order.CustomerName,
            order.CustomerPhone,
            order.CustomerAddress,
            order.DeliveryTime,
            order.Status,
            order.TotalAmount,
            order.DepositAmount,
            order.DepositPaymentMethod,
            order.CompletionPaymentAmount,
            order.CompletionPaymentMethod,
            order.TotalPaidAmount,
            order.Note,
            order.CreatedAt,
            order.UpdatedAt,
            order.Items.Count,
            order.Images.Count,
            previewImages,
            previewThumbnails,
            order.IsInventoryTracked);
    }

    private static OrderDetailResponse MapOrderDetail(
        Order order,
        IReadOnlyDictionary<int, ProductImagePreview> productImages)
    {
        return new OrderDetailResponse(
            order.Id,
            order.OrderCode,
            order.OrderSource,
            order.DeliveryType,
            order.CustomerName,
            order.CustomerPhone,
            order.CustomerAddress,
            order.DeliveryTime,
            order.Status,
            order.TotalAmount,
            order.DepositAmount,
            order.DepositPaymentMethod,
            order.CompletionPaymentAmount,
            order.CompletionPaymentMethod,
            order.TotalPaidAmount,
            order.Note,
            order.CreatedAt,
            order.UpdatedAt,
            order.Items
                .OrderBy(x => x.Id)
                .Select(x => new OrderItemResponse(
                    x.Id,
                    x.ProductId,
                    x.ProductName,
                    x.Quantity,
                    x.UnitPrice,
                    x.Amount,
                    x.ProductId.HasValue && productImages.ContainsKey(x.ProductId.Value)
                        ? productImages[x.ProductId.Value].ImageUrl
                        : null,
                    x.ProductId.HasValue && productImages.ContainsKey(x.ProductId.Value)
                        ? productImages[x.ProductId.Value].ThumbnailUrl
                        : null))
                .ToList(),
            order.Images.OrderBy(x => x.Id).Select(MapOrderImage).ToList(),
            order.Logs
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => new OrderLogResponse(
                    x.Id,
                    x.Action,
                    x.OldValue,
                    x.NewValue,
                    NormalizeUtcDateTime(x.CreatedAt),
                    x.CreatedBy))
                .ToList(),
            order.CompletionPaymentAdjustmentRequests
                .OrderByDescending(x => x.CreatedAt)
                .Select(MapAdjustment)
                .ToList());
    }

    private static OrderCompletionPaymentAdjustmentRequestResponse MapAdjustment(
        OrderCompletionPaymentAdjustmentRequest request)
    {
        return new OrderCompletionPaymentAdjustmentRequestResponse(
            request.Id,
            request.OriginalCompletionPaymentAmount,
            request.RequestedCompletionPaymentAmount,
            request.Reason,
            request.Status,
            NormalizeUtcDateTime(request.CreatedAt),
            request.CreatedBy,
            NormalizeUtcDateTime(request.ReviewedAt),
            request.ReviewedBy);
    }

    private static OrderImageResponse MapOrderImage(OrderImage image)
    {
        return new OrderImageResponse(
            image.Id,
            image.ImageUrl,
            image.ThumbnailUrl,
            image.ImageType,
            NormalizeUtcDateTime(image.CreatedAt));
    }

    private static OrderItem MapOrderItem(OrderItemRequest request)
    {
        return new OrderItem
        {
            ProductId = request.ProductId,
            ProductName = request.ProductName.Trim(),
            Quantity = request.Quantity,
            UnitPrice = request.UnitPrice,
            Amount = request.Quantity * request.UnitPrice
        };
    }

    private static string? ValidateOrder(
        string customerName,
        string? phone,
        string? address,
        decimal depositAmount,
        List<OrderItemRequest> items)
    {
        if (string.IsNullOrWhiteSpace(customerName))
        {
            return "Tên khách hàng là bắt buộc.";
        }

        if (!string.IsNullOrWhiteSpace(phone) && !PhoneRegex.IsMatch(phone.Trim()))
        {
            return "Số điện thoại không hợp lệ.";
        }

        if (string.IsNullOrWhiteSpace(address))
        {
            return "Địa chỉ nhận là bắt buộc.";
        }

        if (depositAmount < 0)
        {
            return "Tiền cọc không được âm.";
        }

        return items.Count == 0 ||
               items.Any(x =>
                   string.IsNullOrWhiteSpace(x.ProductName) ||
                   x.Quantity <= 0 ||
                   x.UnitPrice < 0)
            ? "Sản phẩm, số lượng và đơn giá không hợp lệ."
            : null;
    }

    private static string? ValidateImportRow(OrderImportPreviewRowResponse row)
    {
        if (!ValidStatuses.Contains(row.Status))
        {
            return "Trạng thái import không hợp lệ.";
        }

        if (string.IsNullOrWhiteSpace(row.CustomerName))
        {
            return "Tên khách hàng là bắt buộc.";
        }

        if (string.IsNullOrWhiteSpace(row.CustomerAddress))
        {
            return "Địa chỉ nhận là bắt buộc.";
        }

        if (string.IsNullOrWhiteSpace(row.ProductName))
        {
            return "Tên sản phẩm là bắt buộc.";
        }

        if (row.TotalAmount <= 0)
        {
            return "Tổng tiền phải lớn hơn 0.";
        }

        if (row.DepositAmount < 0 ||
            row.RemainingAmount < 0 ||
            row.CompletionPaymentAmount < 0)
        {
            return "Các số tiền import không được âm.";
        }

        return row.Status == "COMPLETED" && row.TotalPaidAmount < row.TotalAmount
            ? "Đơn hoàn thành phải thanh toán đủ."
            : null;
    }

    private static string? ApplyCompletionPayment(
        Order order,
        string oldStatus,
        decimal? completionPaymentAmount,
        string? completionPaymentMethod)
    {
        if (completionPaymentAmount.HasValue && completionPaymentAmount.Value < 0)
        {
            return "Tiền khách trả nốt không được âm.";
        }

        if (order.Status != "COMPLETED" || oldStatus == "COMPLETED")
        {
            return null;
        }

        var amount = completionPaymentAmount ?? 0;
        if (amount < CalculateOutstandingAmount(order))
        {
            return "Đơn hoàn thành phải thanh toán đủ số tiền còn lại.";
        }

        order.CompletionPaymentAmount = amount;
        order.CompletionPaymentMethod = NormalizePaymentMethod(completionPaymentMethod);
        order.TotalPaidAmount = order.DepositAmount + amount;

        return CalculateOutstandingAmount(order) != 0
            ? "Đơn hoàn thành phải thanh toán đủ số tiền còn lại."
            : null;
    }

    private static decimal CalculateOutstandingAmount(Order order)
    {
        return Math.Max(order.TotalAmount - order.TotalPaidAmount, 0m);
    }

    private static string BuildCompletionPaymentLog(Order order)
    {
        return $"{order.CompletionPaymentAmount} - {NormalizePaymentMethod(order.CompletionPaymentMethod)}";
    }

    private static string NormalizePaymentMethod(string? paymentMethod)
    {
        return paymentMethod?.Trim().ToUpperInvariant() == "BANK_TRANSFER"
            ? "BANK_TRANSFER"
            : "CASH";
    }

    private static string NormalizeOrderSource(string? orderSource)
    {
        var normalized = orderSource?.Trim().ToUpperInvariant();
        return normalized is not null && ValidOrderSources.Contains(normalized)
            ? normalized
            : "WALK_IN";
    }

    // Returns true when the input maps to a valid delivery type (via `normalized`) or is blank (`normalized` is null).
    // Returns false only for a non-blank value outside the allowlist.
    private static bool TryNormalizeDeliveryType(string? deliveryType, out string? normalized)
    {
        var trimmed = deliveryType?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            normalized = null;
            return true;
        }

        var upper = trimmed.ToUpperInvariant();
        if (ValidDeliveryTypes.Contains(upper))
        {
            normalized = upper;
            return true;
        }

        normalized = null;
        return false;
    }

    private static string NormalizePublicOrderSource(string? orderSource)
    {
        var normalized = orderSource?.Trim().ToUpperInvariant();
        return normalized is not null &&
               ValidOrderSources.Contains(normalized) &&
               normalized != "WALK_IN"
            ? normalized
            : "INSTAGRAM";
    }

    private static string BuildPublicOrderNote(string? note)
    {
        var trimmedNote = note?.Trim();
        return string.IsNullOrWhiteSpace(trimmedNote)
            ? "Form công khai từ khách hàng. Địa chỉ giao hàng vui lòng xem thông tin khách cung cấp khi duyệt đơn."
            : trimmedNote;
    }

    private static DateTime NormalizeUtcDateTime(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }

    private static DateTime? NormalizeUtcDateTime(DateTime? value)
    {
        return value.HasValue ? NormalizeUtcDateTime(value.Value) : null;
    }
}
