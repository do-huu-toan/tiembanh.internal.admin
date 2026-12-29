# Business Rules

## Authentication and users

- Default seeded account:
  - Username: `admin`
  - Password: `admin123`
  - Role: `Admin`
- Login only allows active users (`IsActive == true`).
- Passwords are hashed with ASP.NET Core `PasswordHasher<User>`.
- JWT expiration defaults to 12 hours unless `Jwt:ExpireHours` is configured.
- JWT includes role and comma-separated screen permissions.
- Every successfully decoded JWT is checked against the current `Users` row; deleted or inactive accounts are rejected with `401` before protected controller actions run.
- The frontend clears its stored token/profile and redirects to `/login` on any API `401`.
- The authenticated layout does not poll `/auth/me`; an expired, deleted, or deactivated session is detected on the next authenticated API call, whose `401` makes the shared Axios interceptor clear the session.
- Permission changes take effect for a staff account after it logs in again and receives a new JWT/frontend auth profile.
- Authenticated staff can opt the current browser/PWA installation into Web Push notifications for new orders; subscriptions are stored per browser endpoint and reassigned to the latest logged-in user on that device.
- Admin role bypasses permission checks in controller helper methods.
- Non-admin users need matching permission keys for protected actions that explicitly check permissions.
- Backend permission enforcement uses `[PermissionAuthorize]` for fully protected actions/controllers and `PermissionHelper.CanAccess` for conditional response fields.
- A user cannot delete their own currently logged-in account.

## Permission keys

Screen permissions:

- `dashboard`
- `dashboard-finance`
- `products`
- `orders`
- `cash-transactions`
- `customers`
- `attendance`
- `users`
- `greeting-cards`

Action permissions:

- `orders-delete`
- `attendance-edit`
- `attendance-delete`
- `users-delete`

The default `ScreenPermissions` value in `User` and database bootstrap is:

```text
dashboard,products,orders,cash-transactions,customers,attendance,users
```

Newly created `User` entities default to:

```text
dashboard,dashboard-finance,products,orders,cash-transactions,customers,attendance,users
```

## Attendance rules

- Attendance records use active staff `User` rows as employees.
- Staff attendance creation is always assigned to the currently logged-in staff account; a `Staff` user cannot create attendance for another employee.
- A non-deleted attendance record is unique by employee and work date.
- Employee, work date, arrived time, and left time are required on create.
- Left time must be later than arrived time.
- `WorkedMinutes` is calculated on the backend as `LeftAt - ArrivedAt`; the frontend never sends it.
- Updates can change arrived time, left time, and note only. Employee and work date stay fixed to preserve the unique daily record.
- Attendance update requires `attendance-edit`, unless role is `Admin`.
- Delete is soft delete through `IsDeleted = true`; deleted records are excluded from lists and monthly reports.
- Attendance delete requires `attendance-delete`, unless role is `Admin`.
- The attendance monthly report counts working days as the number of non-deleted attendance records in the selected month and sums `WorkedMinutes`.

## Product rules

- Product name is required.
- Product price must be greater than 0.
- Product delete is soft delete: `IsActive = false`.
- Product list excludes inactive products unless `includeInactive=true`.
- Product search matches `Name.Contains(keyword)`.
- Product images are ordered by `SortOrder`.
- The primary image is the first image by `SortOrder`, falling back to legacy `Product.ImageUrl`.
- New product and order uploads are converted to WebP originals plus WebP thumbnails. Existing `ImageUrl` values are preserved during thumbnail migration.
- Product image delete removes the `ProductImage` row and recalculates primary image URL.
- Product image delete does not remove the physical image file.

## Order rules

Valid order statuses:

- `PENDING_APPROVAL`
- `CREATED`
- `PROCESSING`
- `DELIVERED`
- `COMPLETED`
- `CANCELLED`

Order creation:

- Must include at least one item.
- Customer name is required.
- Customer address is required.
- Customer phone is optional; when provided it must match `^(0|\+84)[0-9]{9,10}$`.
- Order source defaults to `WALK_IN` and valid values are `ZALO`, `INSTAGRAM`, `TIKTOK`, `WALK_IN`, `OTHER`.
- Delivery type is optional. When provided it must be one of `PROVINCE_SHIPPING`, `INNER_CITY_SHIPPING`, `STORE_PICKUP`; an invalid value returns `400 BadRequest` with "Hình thức giao hàng không hợp lệ.". A blank value is stored as `null` ("chưa gắn nhãn"). The admin create form defaults delivery type to `STORE_PICKUP`.
- In the frontend, `WALK_IN` orders default customer name to `Vãng lai`, customer address to `Tại cửa hàng`, and delivery time to the current local date/time when the fields are blank.
- Deposit amount cannot be negative.
- Each item must have non-empty product name, quantity greater than 0, and unit price greater than or equal to 0.
- Item amount is calculated as `Quantity * UnitPrice`.
- Total amount is sum of item amounts.
- Total paid amount starts as `DepositAmount`.
- New orders always start with status `CREATED`.
- Order code format is `DHyyyyMMdd####`, for example `DH202606020001`.
- Order code sequence is based on the highest existing suffix for the current Vietnam local date prefix plus 1.
- Order create flows retry when the database rejects a duplicated `OrderCode`, protecting public/admin/import creation from concurrent collisions.
- New orders created from the admin UI or the public order form trigger Web Push notifications to active staff browsers that can access `orders`.
- Public customer order form submits a lightweight order with status `PENDING_APPROVAL`, default item name `Hoa theo yêu cầu`, default address `Xem ghi chú`, and deposit payment method `CASH`.
- Public customer order form requires delivery time.
- Public customer order form accepts optional reference images and stores them as order images with `ImageType = REFERENCE`.
- Public customer order form allows sources `INSTAGRAM`, `ZALO`, `TIKTOK`, `OTHER` and defaults to `INSTAGRAM`.

Order import:

- Bulk import uses the Excel template exposed by the UI.
- Each non-empty Excel row represents one order with exactly one imported order item.
- If `Kênh liên hệ` is blank, `OrderSource = OTHER`.
- If `Khách hàng` is blank, customer name defaults to `Vãng lai`.
- Because the template has no address column, imported orders default `CustomerAddress = Tại cửa hàng`.
- If `Đơn đặt hàng` is blank, product name defaults to `Hoa`.
- If `Cọc` is blank, deposit defaults to `0`.
- `TotalAmount` is taken from the `Tổng` column.
- If `Còn lại` is blank, the row is treated as fully paid and imported as `COMPLETED`.
- If `Còn lại` has a value greater than `0`, the row is imported as an unpaid/non-completed order according to the mapped source status.
- Payment code mapping:
  - `CK` => `BANK_TRANSFER`
  - `TM` => `CASH`
  - `CK-TM` => deposit `BANK_TRANSFER`, completion `CASH`
  - `TM-CK` => deposit `CASH`, completion `BANK_TRANSFER`
- Any other non-blank payment code is rejected in preview.
- Source status mapping:
  - `Đã đặt hàng` => `CREATED`
  - `Đã phê duyệt` => `PROCESSING`
  - `Đã giao hàng` with remaining amount > 0 => `DELIVERED`
  - `Đã giao hàng` with blank remaining amount => `COMPLETED`
- Any other non-blank source status is rejected in preview.
- Import preview validates the file before database write. If any row is invalid, the backend returns an Excel error file with an `Error` column appended.
- Import write happens only after the user confirms the preview result.

Order update:

- Replaces all existing order items with the request items.
- Recalculates total and remaining amount.
- Recalculates total paid amount as `DepositAmount + CompletionPaymentAmount` when completion payment already exists.
- Upserts customer information by phone only when phone is present.
- Adds an order log "Đơn được cập nhật".
- Adds a "Trạng thái thay đổi" log when status changes.
- A `null`/blank delivery type in the request keeps the current value so older cached PWA clients cannot erase it; a non-null valid value is applied, and a change adds a "Hình thức giao hàng thay đổi" log with the old and new values. The update endpoint therefore cannot clear a delivery type back to `null`.
- Orders already in `COMPLETED` status cannot be updated and return `400 BadRequest` with "Đơn hàng đã hoàn thành và không thể chỉnh sửa.".

Order status update:

- Only accepts valid statuses.
- Updates `UpdatedAt`.
- Adds a "Trạng thái thay đổi" log.
- Orders already in `COMPLETED` status cannot change status and return `400 BadRequest` with "Đơn hàng đã hoàn thành và không thể chỉnh sửa.".
- When moving an order to `COMPLETED` from another status, the outstanding amount calculated from `TotalAmount - TotalPaidAmount` must be covered by `CompletionPaymentAmount`; the backend keeps `DepositAmount` unchanged, records the actual amount received, records `CompletionPaymentMethod`, sets `TotalPaidAmount = DepositAmount + CompletionPaymentAmount`, and rejects completion if the calculated outstanding amount is not `0`.
- `TotalPaidAmount` can be greater than `TotalAmount`.
- Completion payment is recorded in order logs as "Khách thanh toán nốt".
- Orders already in `COMPLETED` status can still create a separate completion-payment adjustment request when the recorded final payment amount was entered incorrectly.
- Completion-payment adjustment requests are only allowed for `COMPLETED` orders.
- Adjustment request reason is required.
- A completed order can only have one pending completion-payment adjustment request at a time.
- Only users with role `Admin` can approve or reject a completion-payment adjustment request.
- Approving an adjustment request updates `CompletionPaymentAmount` to the requested value, recalculates `TotalPaidAmount = DepositAmount + CompletionPaymentAmount`, keeps `DepositPaymentMethod` and `CompletionPaymentMethod` unchanged, and records order logs.
- Rejecting an adjustment request does not change order payment amounts and records order logs.

Order delete:

- Requires `orders-delete` permission unless role is Admin.
- Hard deletes the order row.
- Related items, images, and logs cascade delete by EF relationship.

Order images:

- Multiple files can be uploaded.
- `imageType` defaults to `REFERENCE`.
- UI also uses `FINISHED`.
- New uploads store both `ImageUrl` and `ThumbnailUrl`; list screens use thumbnail URLs and detail screens use full image URLs.
- Upload adds an order log "Thêm ảnh đơn hàng".
- Image delete removes the database row, adds a "Xóa ảnh đơn hàng" log, and does not remove the physical file.

## Customer rules

- Customer full name and phone are required on create.
- Phone has a unique index.
- Customer search matches phone, full name, or address and returns up to 30 most recently updated records.
- Creating or updating an order upserts customer by phone:
  - If no customer exists for the phone, create one.
  - If customer exists, update full name, address, and `UpdatedAt`.

## Cash transaction rules

- Cash transaction type is represented by string.
- UI uses:
  - `INCOME`
  - `EXPENSE`
- UI requires category and amount greater than 0 before save.
- UI treats transaction datetime input as Hanoi time (`Asia/Ho_Chi_Minh`) and sends the equivalent ISO timestamp to the backend.
- Backend currently does not enforce strong validation for cash transaction type/amount/category beyond trimming category.
- Transaction list can be filtered by date range and type.
- Transactions are ordered by `TransactionDate` descending and then id descending.

## Dashboard rules

- Dashboard periods are today, this week, and this month.
- Week starts on Monday.
- Dashboard order counts are based on `DeliveryTime`, not `CreatedAt` and not order-log/history timestamps.
- Orders without `DeliveryTime` are excluded from delivery-date dashboard period counts and revenue charting.
- Total orders for a period are counted by `DeliveryTime`.
- `PENDING_APPROVAL`, `CREATED`, `PROCESSING`, `DELIVERED`, `COMPLETED`, and `CANCELLED` counts are counted by current `Status` plus `DeliveryTime`.
- Dashboard summary accepts optional `year` and `month` query parameters for the monthly finance/report block. When omitted or invalid, it falls back to the current Vietnam-local month.
- The today, week, current-month, delivery-today, and due-soon operational cards stay anchored to the current Vietnam-local date even when the monthly finance/report block is switched to a past month.
- Monthly revenue is the sum of `TotalPaidAmount` for completed orders with `DeliveryTime` in the selected report month.
- Monthly income and expense come from cash transactions by `TransactionDate` in the selected report month.
- Estimated profit is `totalRevenue + totalIncome - totalExpense`.
- Revenue chart accepts optional `year` and `month`, defaults to the current Vietnam-local month, groups completed orders by `DeliveryTime.Date`, and sums `TotalPaidAmount`.
- Monthly dashboard report export accepts optional `year` and `month`, returns a Vietnamese Excel workbook, and includes selected-month order counts by status, monthly revenue/finance values, daily revenue rows, completed-order detail rows, and cash transaction detail rows when permitted.
- Exported cash transaction totals follow the same permission rule as the dashboard UI: users without `cash-transactions` receive no income, expense, or estimated-profit values in the workbook.
- Dashboard also exposes:
  - orders needing delivery today: non-completed, non-cancelled orders with `DeliveryTime` today.
  - due soon orders: non-completed, non-cancelled orders with `DeliveryTime` in the next 3 days after today.
- Dashboard only returns monthly finance values (`totalRevenue`, `totalIncome`, `totalExpense`, `estimatedProfit`), the monthly revenue filter UI, revenue-chart data, and monthly report export when the user has `dashboard-finance` permission or role `Admin`; users without that permission still see order counts.

## Upload/storage rules

- Product uploads are saved under `/uploads/products`.
- Order uploads are saved under `/uploads/orders`.
- New file names are generated as GUID without dashes with `.webp` for originals and `_thumb.webp` for thumbnails.
- New uploaded images are decoded by ImageSharp; invalid or corrupt image files fail the upload instead of being stored.
- The gateway and ASP.NET multipart parser limit the combined multipart request body to 50 MB.
- Legacy image thumbnail migration is idempotent: it only updates rows with `ImageUrl` and no `ThumbnailUrl`, skips missing files, never deletes originals, and never changes `ImageUrl`.

## Digital greeting cards

- A greeting card is created by staff for a customer and may be linked to an order; creating a card does not mutate order/customer business data.
- A card is created as `Draft`; only `Active` cards with an unexpired date can be opened publicly.
- Revoking a card immediately blocks public content. Re-activating a revoked card issues a new public token; the previous QR remains invalid.
- Expiry is optional. A card with no expiry remains active until staff revoke it.
- Public access uses an unguessable token and exposes only names/message/theme/audio needed by the card view. The token is a bearer link and must not be logged.
- Message content is plain text. The public page types text by grapheme where supported, offers skip/replay, honors reduced-motion preference, and only attempts audio playback after a user gesture.
- Greeting photo is optional and uploaded by staff, limited to 10 MB; the existing image processing pipeline converts it to WebP. Staff can replace or remove it.
- Opening a valid card increments its open count and records first/last opened timestamps.
- Admin permission key: `greeting-cards`. The anonymous public read endpoint does not require that permission.
