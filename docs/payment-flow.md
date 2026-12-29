# Payment and Cash Flow

## Main files

Backend:

- `backend/FlowerShop.Api/Controllers/OrdersController.cs`
- `backend/FlowerShop.Api/Controllers/CashTransactionsController.cs`
- `backend/FlowerShop.Api/Controllers/DashboardController.cs`
- `backend/FlowerShop.Application/Services/CashTransactionService.cs`
- `backend/FlowerShop.Application/Services/DashboardService.cs`
- `backend/FlowerShop.Application/Repositories/ICashTransactionRepository.cs`
- `backend/FlowerShop.Application/Repositories/IDashboardRepository.cs`
- `backend/FlowerShop.Infrastructure/Repositories/CashTransactionRepository.cs`
- `backend/FlowerShop.Infrastructure/Repositories/DashboardRepository.cs`
- `backend/FlowerShop.Domain/Entities/CashTransaction.cs`
- `backend/FlowerShop.Application/Dtos/CashTransactionDtos.cs`

Frontend:

- `frontend/pages/orders/index.vue`
- `frontend/pages/orders/new.vue`
- `frontend/pages/orders/[id].vue`
- `frontend/pages/cash-transactions.vue`
- `frontend/pages/dashboard.vue`

## Order payment fields

Orders track deposit information directly:

- `TotalAmount`: sum of order item amounts.
- `DepositAmount`: deposit entered for the order.
- `DepositPaymentMethod`: deposit method.
- `CompletionPaymentAmount`: actual amount received at completion.
- `CompletionPaymentMethod`: completion payment method.
- `TotalPaidAmount`: `DepositAmount + CompletionPaymentAmount`.
- When an order is moved to `COMPLETED`, the customer must pay at least the outstanding amount calculated from `TotalAmount - TotalPaidAmount`. The backend accepts `CompletionPaymentAmount` and `CompletionPaymentMethod`, keeps `DepositAmount` unchanged, recalculates `TotalPaidAmount`, and rejects completion unless the order is fully paid.
- `TotalPaidAmount` can be greater than `TotalAmount`.
- Orders already in `COMPLETED` status cannot be updated or moved to another status, but users with `orders-delete` permission and Admin users can still delete them.
- If the recorded `CompletionPaymentAmount` was wrong after the order is already `COMPLETED`, users can create a separate adjustment request with a required reason.
- Only role `Admin` can approve or reject a completion-payment adjustment request.
- Approving an adjustment request updates `CompletionPaymentAmount` and recalculates `TotalPaidAmount`; rejecting it leaves payment amounts unchanged.
- Public customer order form can set an initial `DepositAmount`; because that form does not ask for deposit method, the backend stores `DepositPaymentMethod = CASH` by default.

Deposit method normalization:

- `BANK_TRANSFER` stays `BANK_TRANSFER`.
- Any other value becomes `CASH`.

Completion payment method uses the same normalization.

UI labels:

- `CASH`: Tien mat.
- `BANK_TRANSFER`: Chuyen khoan.

Important current behavior:

- Creating/updating an order deposit does not automatically create a `CashTransaction`.
- Completing an order with a completion payment also does not automatically create a `CashTransaction`; it only updates order payment fields and order logs.
- Approving a completion-payment adjustment request also does not automatically create or update a `CashTransaction`; it only updates order payment fields and order logs.
- Order detail displays the completion payment amount, completion payment method, and total paid amount.
- Order import preview also shows the normalized deposit/completion breakdown before the final import write.
- Cash transactions are managed separately.

## Cash transaction data

Fields:

- `Id`
- `Type`
- `Category`
- `Amount`
- `Description`
- `TransactionDate`
- `CreatedAt`

UI transaction types:

- `INCOME`
- `EXPENSE`

## Cash transaction CRUD

Backend route:

- `api/CashTransactions` from controller route.
- `api/cash-transactions` explicit route.

Frontend uses:

- `/cash-transactions`

Datetime handling:

- The transaction datetime input is shown as Hanoi time (`Asia/Ho_Chi_Minh`).
- Saving converts the Hanoi datetime-local value to an ISO timestamp before sending it to the API.

List endpoint:

- `GET /api/cash-transactions`
- Paged list endpoint: `GET /api/cash-transactions/paged`

Permission:

- Requires `cash-transactions` permission unless role is `Admin`.

Filters:

- `fromDate`
- `toDate`
- `type`

Sorting:

- `TransactionDate` descending.
- `Id` descending.
- PostgreSQL indexes cover `TransactionDate`+`Id` sorting and `Type`+`TransactionDate` filtering. Date filters use range comparisons so the indexes can be used.
- The `/cash-transactions` frontend page uses the paged endpoint with server-side pagination. The response shape is `{ items, total, page, pageSize }`, defaults to page 1 with 10 rows, and caps `pageSize` at 100.

Create endpoint:

- `POST /api/cash-transactions`

Update endpoint:

- `PUT /api/cash-transactions/{id}`

Delete endpoint:

- `DELETE /api/cash-transactions/{id}`

## Validation

Frontend validation:

- Category is required.
- Amount must be greater than 0.

Backend behavior:

- Trims category and description.
- Stores type and amount as provided.
- Does not currently enforce allowed type values or positive amount.

## Dashboard finance logic

Endpoint:

- `GET /api/dashboard/summary`

Query params:

- `year`
- `month`

Monthly values:

- `totalRevenue`: sum of completed order `TotalPaidAmount`, filtered by `DeliveryTime` in the selected report month.
- `totalIncome`: sum of cash transactions where `Type == "INCOME"` and `TransactionDate` in the selected report month.
- `totalExpense`: sum of cash transactions where `Type == "EXPENSE"` and `TransactionDate` in the selected report month.
- `estimatedProfit`: `totalRevenue + totalIncome - totalExpense`.

When `year` or `month` is omitted or invalid, the dashboard summary falls back to the current Vietnam-local month. The dashboard operational cards for today, this week, current month, delivery today, and due soon remain based on the current Vietnam-local date even when the finance/report month is changed.

Permission:

- Users without `dashboard-finance` permission receive selected-month order counts, but monthly finance values (`totalRevenue`, `totalIncome`, `totalExpense`, `estimatedProfit`) are returned as `null` and hidden by the frontend.
- The monthly revenue filter UI, revenue chart, and monthly report export require `dashboard-finance` permission unless role is `Admin`.

Revenue chart endpoint:

- `GET /api/dashboard/revenue-chart`

Query params:

- `year`
- `month`

Behavior:

- Defaults to current year/month.
- Includes completed orders only.
- Filters by `DeliveryTime`.
- Groups by `DeliveryTime.Date`.
- Sums `TotalPaidAmount` per date.

Monthly report export endpoint:

- `GET /api/dashboard/monthly-report/export`

Query params:

- `year`
- `month`

Behavior:

- Returns an Excel workbook named `dashboard-report-yyyy-MM.xlsx`.
- Requires `dashboard-finance` permission unless role is `Admin`.
- Includes a Vietnamese summary sheet with selected-month order counts by status, completed-order revenue, and cash-flow values.
- Includes a daily revenue sheet grouped by completed order `DeliveryTime.Date`.
- Includes a transaction detail sheet with completed orders from the selected month plus cash transaction detail rows when the user has `cash-transactions`; otherwise the sheet still includes completed-order rows and states that the user has no permission to view cash transaction rows.
- Uses the same `dashboard-finance` permission gate as the dashboard JSON summary.

## Business interpretation

There are two separate finance concepts:

- Order revenue: calculated from completed orders.
- Cash flow: manually entered income/expense records.

These are not automatically reconciled in current code. Any future reconciliation feature should explicitly define whether order deposits/completions create cash transactions or stay manually managed.
