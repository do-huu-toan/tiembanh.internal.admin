# Order Flow

## Main files

Backend:

- `backend/FlowerShop.Api/Controllers/OrdersController.cs`
- `backend/FlowerShop.Api/Controllers/PushSubscriptionsController.cs`
- `backend/FlowerShop.Application/Services/OrderService.cs`
- `backend/FlowerShop.Application/Services/OrderCodeService.cs`
- `backend/FlowerShop.Application/Services/PushSubscriptionService.cs`
- `backend/FlowerShop.Application/Repositories/IOrderRepository.cs`
- `backend/FlowerShop.Application/Repositories/IPushSubscriptionRepository.cs`
- `backend/FlowerShop.Infrastructure/Repositories/OrderRepository.cs`
- `backend/FlowerShop.Infrastructure/Repositories/PushSubscriptionRepository.cs`
- `backend/FlowerShop.Infrastructure/Notifications/WebPushService.cs`
- `backend/FlowerShop.Domain/Entities/Order.cs`
- `backend/FlowerShop.Domain/Entities/OrderItem.cs`
- `backend/FlowerShop.Domain/Entities/OrderImage.cs`
- `backend/FlowerShop.Domain/Entities/OrderLog.cs`
- `backend/FlowerShop.Domain/Entities/OrderCompletionPaymentAdjustmentRequest.cs`
- `backend/FlowerShop.Domain/Entities/PushSubscription.cs`
- `backend/FlowerShop.Application/Dtos/OrderDtos.cs`
- `backend/FlowerShop.Application/Dtos/OrderImportDtos.cs`
- `backend/FlowerShop.Application/Dtos/OrderResponseDtos.cs`
- `backend/FlowerShop.Application/Dtos/PushSubscriptionDtos.cs`
- `backend/FlowerShop.Infrastructure/Imports/OrderImportService.cs`

Frontend:

- `frontend/layouts/default.vue`
- `frontend/pages/orders/index.vue`
- `frontend/pages/orders/new.vue`
- `frontend/pages/orders/[id].vue`
- `frontend/service-worker/sw.ts`
- `frontend/public/templates/import-order-template.xlsx`

## Status lifecycle

Valid statuses:

- `PENDING_APPROVAL`
- `CREATED`
- `PROCESSING`
- `DELIVERED`
- `COMPLETED`
- `CANCELLED`

The backend validates status values for full update and status patch.

UI labels:

- `PENDING_APPROVAL`: Cho duyet
- `CREATED`: Da tao
- `PROCESSING`: Dang xu ly
- `DELIVERED`: Da giao
- `COMPLETED`: Hoan thanh
- `CANCELLED`: Da huy

## Order code generation

`OrderCodeService.GenerateAsync` uses:

```text
DH{BusinessTime.GetVietnamToday():yyyyMMdd}{sequence:D4}
```

The date prefix follows Vietnam local time (`UTC+07:00`) through `BusinessTime`.
Sequence is `max(existing order-code suffix for today's prefix) + 1`.

Order create flows retry on `Orders.OrderCode` unique-key collisions so concurrent public/admin/import requests can regenerate a fresh code instead of failing immediately.

## Create order

Frontend route: `/orders/new`

Backend endpoint: `POST /api/orders`

Request includes:

- Order source.
- Optional delivery type (`PROVINCE_SHIPPING`, `INNER_CITY_SHIPPING`, `STORE_PICKUP`).
- Customer name and address.
- Optional customer phone.
- Optional delivery time.
- Optional note.
- Deposit amount.
- Deposit payment method.
- Order items.

Backend behavior:

1. Rejects empty item list.
2. Validates customer fields, phone, deposit, and items.
3. Maps items and calculates each item amount as `quantity * unitPrice`.
4. Calculates total amount and remaining amount.
5. Generates order code.
6. Normalizes order source to `ZALO`, `INSTAGRAM`, `TIKTOK`, `WALK_IN`, or `OTHER`.
6b. Validates delivery type against the allowlist (blank stored as `null`); rejects other values with "Hình thức giao hàng không hợp lệ.".
7. Creates order with status `CREATED`.
8. Normalizes deposit method to `CASH` or `BANK_TRANSFER`.
9. Upserts customer by phone only when phone is present.
10. Saves order.
11. Adds order log "Đơn được tạo".
12. Returns full order detail.
13. Asynchronously sends Web Push notifications for the new order to active staff browsers that can access orders.

Frontend defaults:

- When the source is `WALK_IN`, the create/edit form pre-fills blank customer name with `Vãng lai`, blank customer address with `Tại cửa hàng`, and blank delivery time with the current local datetime.
- In both create and edit forms, the product picker suggests matching products as the user types and filters by product name case-insensitively on the already loaded product list.

## Public order form

Frontend route: `/dat-hoa`

Backend endpoint: `POST /api/orders/public-request`

Backend behavior:

- Accepts multipart form data from anonymous customers.
- Requires contact account name.
- Requires delivery time.
- Accepts source `INSTAGRAM`, `ZALO`, `TIKTOK`, or `OTHER`; defaults to `INSTAGRAM`.
- Accepts optional phone, optional note, optional deposit amount, and optional reference images.
- Creates one placeholder order item named `Hoa theo yêu cầu` with `Quantity = 1` and `UnitPrice = 0`.
- Creates the order with status `PENDING_APPROVAL`.
- Stores `CustomerAddress = Xem ghi chú` because the public form does not collect a dedicated address field.
- Stores uploaded images as `REFERENCE` order images.
- Uploaded public reference images are converted to WebP and receive thumbnails through `ImageProcessingService`.
- Returns the created `orderCode` so the public page can show a confirmation message.
- Also triggers the same new-order Web Push notification flow used by admin-created orders.

## Browser push subscriptions

Backend endpoints:

- `POST /api/push-subscriptions`
- `POST /api/push-subscriptions/unsubscribe`
- `POST /api/push-subscriptions/test`

Behavior:

- The authenticated admin shell can subscribe the current browser/PWA installation to new-order Web Push notifications from the header bell action.
- The backend stores one row per browser endpoint with the owning `UserId`, VAPID keys remain in configuration, and invalid endpoints reported by push delivery are deleted automatically.
- The frontend subscription public key and backend signing key pair must come from the same production VAPID configuration. After changing either key, existing browser subscriptions must be unsubscribed and subscribed again.
- Notification payloads deep-link to `/orders/{id}` so clicking the notification opens the matching order detail page.
- The authenticated test endpoint sends a diagnostic notification only to the current user's subscriptions and returns subscription, delivered, invalid, and failed counts. Its optional JSON body accepts `title` (maximum 100 characters), `body` (maximum 300 characters), and an internal `url` beginning with `/`; omitted or blank fields use the default test content. Failed deliveries also include the provider host, HTTP status code when available, exception type, and a safe error message without exposing subscription keys or the full endpoint. A delivered result means the browser push service accepted the message; operating-system notification settings can still prevent it from being displayed.

## Bulk import

Frontend route: `/orders`

Backend endpoints:

- `POST /api/orders/import-preview`
- `POST /api/orders/import`

Backend behavior:

- Preview accepts a multipart Excel file and parses sheet `Đơn đặt hàng`.
- The first 12 columns must match the import template headers.
- Blank rows are ignored.
- Each valid Excel row becomes one imported order containing one order item with `Quantity = 1` and `UnitPrice = TotalAmount`.
- Import preview normalizes defaults for source, customer name, address, product name, deposit, payment method, and status.
- If any row is invalid, preview does not return JSON; instead it returns an Excel workbook with an appended `Error` column describing each failed row.
- If preview succeeds, the frontend shows the normalized rows in a preview table and only then allows the final import call.
- Final import creates orders directly in the database, generates normal order codes, preserves imported timestamps, and adds import/order-status logs.

## Update order

Frontend route: `/orders/[id]` edit mode.

Backend endpoint: `PUT /api/orders/{id}`

Backend behavior:

- Validates requested status.
- Validates customer fields, optional phone, deposit, and items.
- Removes all existing order items.
- Recreates items from request.
- Recalculates total and remaining amount.
- Recalculates total paid amount from deposit and completion payment data.
- Updates customer details, delivery time, note, deposit, payment method, status, and `UpdatedAt`.
- Upserts customer by phone only when phone is present.
- Adds log "Đơn được cập nhật".
- Keeps the current delivery type when the request value is `null`/blank; applies a valid value and logs "Hình thức giao hàng thay đổi" on change; rejects invalid values with "Hình thức giao hàng không hợp lệ.".
- Rejects updates for orders that are already `COMPLETED` with `400 BadRequest` and "Đơn hàng đã hoàn thành và không thể chỉnh sửa.".
- Adds log "Trạng thái thay đổi" if status changed.

## Status update

Frontend route: `/orders`

Backend endpoint: `PATCH /api/orders/{id}/status`

Backend behavior:

- Validates requested status.
- If moving to `COMPLETED` from another status, requires `CompletionPaymentAmount` to cover the outstanding amount calculated from `TotalAmount - TotalPaidAmount`.
- Stores the actual amount customer paid in `CompletionPaymentAmount` and the normalized completion method in `CompletionPaymentMethod`.
- Keeps `DepositAmount` unchanged, sets `TotalPaidAmount = DepositAmount + CompletionPaymentAmount`, and logs "Khách thanh toán nốt".
- Rejects status updates for orders that are already `COMPLETED` with `400 BadRequest` and "Đơn hàng đã hoàn thành và không thể chỉnh sửa.".
- Updates `Status` and `UpdatedAt`.
- Adds log "Trạng thái thay đổi".
- Returns full order detail.

## Completion payment adjustment request

Frontend route: `/orders/[id]`

Backend endpoints:

- `POST /api/orders/{id}/completion-payment-adjustments`
- `PATCH /api/orders/{id}/completion-payment-adjustments/{requestId}/approve`
- `PATCH /api/orders/{id}/completion-payment-adjustments/{requestId}/reject`

Backend behavior:

- Only `COMPLETED` orders can create adjustment requests for a wrong `CompletionPaymentAmount`.
- The create request payload includes the requested new completion-payment amount and a required reason.
- The backend snapshots the current `CompletionPaymentAmount` into the request row as `OriginalCompletionPaymentAmount`.
- Only one `PENDING` adjustment request is allowed per order.
- `Admin` is required to approve or reject a request.
- Approving a request updates `Order.CompletionPaymentAmount`, recalculates `TotalPaidAmount = DepositAmount + CompletionPaymentAmount`, updates `UpdatedAt`, and adds an order log.
- Rejecting a request leaves payment amounts unchanged and adds an order log.

Detail response now also includes `completionPaymentAdjustmentRequests`, ordered newest first.

## Delete order

Backend endpoint: `DELETE /api/orders/{id}`

Permission:

- Requires `orders-delete`, unless user role is Admin.

Behavior:

- Hard deletes order.
- Related order items, images, and logs cascade delete.
- Physical uploaded files are not deleted.

## List and filters

Frontend route: `/orders`

Backend endpoint: `GET /api/orders`

Paged endpoint: `GET /api/orders/paged`

Implementation note:

- The backend uses EF Core `AsSplitQuery()` for order list loading because it includes both `Items` and `Images`.
- The paged endpoint returns `{ items, total, page, pageSize }`, defaults to page 1 with 10 rows, and caps `pageSize` at 100. The order management page uses this endpoint for server-side pagination.
- PostgreSQL performance indexes cover order code uniqueness, status, customer phone, created/updated timestamps, delivery-time sorting, status+delivery dashboard filters, and child-table `OrderId` lookups. Date filters use range comparisons instead of extracting `.Date` from the column so these indexes can be used.

Supported query filters:

- `keyword`: matches order code, customer name, or customer phone.
- `status`.
- `deliveryType`: `PROVINCE_SHIPPING`, `INNER_CITY_SHIPPING`, `STORE_PICKUP`, or `NONE` for orders without a delivery type. The order list page exposes this as a "Hình thức giao" select and syncs it to the URL query so refresh/shared links keep the filter. The list cards show a colored delivery-type tag next to the status tag.
- `createdDate`.
- `deliveryDate`.
- `createdFrom`, `createdTo`.
- `deliveryFrom`, `deliveryTo`.
- `updatedFrom`, `updatedTo`.

Sorting:

- Newest `DeliveryTime` first. Orders without `DeliveryTime` are listed after orders that have a delivery time, with `CreatedAt` and id as tie-breakers.

Frontend list behavior:

- The visible list filter only exposes one delivery-date input.
- Choosing a delivery date reloads the first page immediately with `deliveryDate`; clearing that input removes the single-date filter and restores the default list.
- The dashboard can still open the list with a delivery-date range through query params, and the list shows a dismissible info state for that active range.
- The order management page lazy-loads the paged endpoint from a quiet bottom sentinel: changing tab, keyword, or date filters reloads page 1, and user scroll events check the sentinel's viewport position to append the next page before the user reaches the end. Initial list loading and load-more states use Ant Design Vue skeleton cards instead of a spinner-only state; the idle sentinel stays visually quiet while more pages are available and disappears when all rows are loaded.
- Order list/detail images use native lazy loading and async decoding for thumbnails and in-page image grids so large media sets do not eagerly load before they are near the viewport.
- Order cards show delivery time but no longer show created date.

List response includes:

- Counts of items and images.
- Up to 4 preview image URLs.

Preview images are composed from:

1. Explicit order images by id.
2. Product primary images for order items.
3. Distinct URLs.
4. First 4 only.

List cards render `previewThumbnailUrls` for network efficiency, while preview modals and detail pages continue to use `previewImageUrls`/`ImageUrl` for full-quality display.

## Detail view

Frontend route: `/orders/[id]`

Backend endpoint: `GET /api/orders/{id}`

Implementation note:

- The backend uses EF Core `AsSplitQuery()` for order detail loading because it includes `Items`, `Images`, and `Logs`.

Response includes:

- Order fields.
- Items with product primary image URL when `ProductId` exists.
- Images ordered by id.
- Logs ordered newest first.
- Frontend detail view formats log and adjustment timestamps in `Asia/Ho_Chi_Minh` so order history shows Vietnam local time consistently instead of the browser or UTC default.
- Backend normalizes order log, order image, and completion-adjustment timestamps to UTC in API responses because PostgreSQL `timestamp without time zone` columns (with `Npgsql.EnableLegacyTimestampBehavior`) round-trip `DateTime` values with `Kind = Unspecified`; this keeps the JSON `Z` suffix so the frontend can convert correctly to Vietnam time.
- When an order is in `PENDING_APPROVAL`, the detail page shows a direct approve action that updates the status to `CREATED` through the existing status-patch endpoint.

## Order image flow

Frontend uploads images from detail view.

Backend endpoint: `POST /api/orders/{id}/images`

Rules:

- Multipart form field `files` contains one or more files.
- Form field `imageType` defaults to `REFERENCE`.
- UI supports `REFERENCE` and `FINISHED`.
- Files are processed by `ImageProcessingService`, converted to WebP, resized to a maximum dimension of 1920 pixels, and saved to `wwwroot/uploads/orders`.
- A 300 pixel WebP thumbnail is saved beside the original file using the same GUID stem and `_thumb.webp` suffix.
- The combined multipart request is limited to 50 MB.
- Database stores `/uploads/orders/<guid>.webp` in `ImageUrl` and `/uploads/orders/<guid>_thumb.webp` in `ThumbnailUrl` for new uploads.
- Upload adds log "Thêm ảnh đơn hàng".
- Detail view also allows deleting each uploaded order image from the image grid.

Delete endpoint:

- `DELETE /api/orders/{id}/images/{imageId}`
- Deletes database row.
- Adds log "Xóa ảnh đơn hàng".
- Does not delete physical file.

## Customer side effect

Order create/update calls `UpsertCustomerAsync`:

- If phone is blank, no customer action.
- If phone is new, create customer.
- If phone exists, update full name, address, and `UpdatedAt`.

Because phone is optional, orders without phone do not create or update a customer row.

## Payment fields in orders

- `DepositAmount`: amount already paid as deposit.
- `DepositPaymentMethod`: normalized to `CASH` or `BANK_TRANSFER`.
- `CompletionPaymentAmount`: actual amount received when the order is completed.
- `CompletionPaymentMethod`: normalized completion payment method, `CASH` or `BANK_TRANSFER`.
- `TotalPaidAmount`: `DepositAmount + CompletionPaymentAmount`; it may be greater than `TotalAmount`.
- `OrderCompletionPaymentAdjustmentRequest`: post-completion review workflow for correcting `CompletionPaymentAmount` with admin approval.

Completing an order with `CompletionPaymentAmount` requires the amount to cover the outstanding balance calculated from `TotalAmount - TotalPaidAmount`. The backend records the actual received amount and method, leaves `DepositAmount` unchanged, recalculates `TotalPaidAmount`, and logs "Khách thanh toán nốt". There is no direct automatic cash transaction created from an order deposit or completion payment in current code.
