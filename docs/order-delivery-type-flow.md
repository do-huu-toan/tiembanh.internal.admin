# Order Delivery Type Flow

Status: implemented. The rules here are also reflected in `docs/order-flow.md` and `docs/business-rules.md`; this document remains the detailed reference for the feature.

Implementation note: the order list uses a card layout for both mobile and desktop (there is no separate desktop list table), so the delivery-type tag is shown in the card header next to the status tag rather than as a table column.

## Main files

Backend:

- `backend/FlowerShop.Api/Controllers/OrdersController.cs`
- `backend/FlowerShop.Application/Services/OrderService.cs`
- `backend/FlowerShop.Application/Dtos/OrderDtos.cs`
- `backend/FlowerShop.Application/Dtos/OrderResponseDtos.cs`
- `backend/FlowerShop.Application/Dtos/OrderServiceDtos.cs`
- `backend/FlowerShop.Application/Repositories/RepositoryModels.cs`
- `backend/FlowerShop.Infrastructure/Repositories/OrderRepository.cs`
- `backend/FlowerShop.Infrastructure/Persistence/AppDbContext.cs`
- `backend/FlowerShop.Infrastructure/Persistence/DbBootstrapper.cs`
- `backend/FlowerShop.Domain/Entities/Order.cs`

Frontend:

- `frontend/utils/orderDeliveryType.ts` (new)
- `frontend/pages/orders/index.vue`
- `frontend/pages/orders/new.vue`
- `frontend/pages/orders/[id].vue`

## Purpose

Each order can carry one delivery-type label so staff can see at a glance whether an order ships to another province, ships inside the city, or is picked up at the shop. The label is shown with a distinct color on the order list and can be used as a list filter.

The change is additive and follows the existing `OrderSource` pattern: a string column validated against an allowlist in `OrderService`.

## Delivery type values

Valid values:

- `PROVINCE_SHIPPING`
- `INNER_CITY_SHIPPING`
- `STORE_PICKUP`

An order has at most one delivery type. `null` means the order has no label yet.

UI labels and colors (Ant Design Vue `a-tag` preset colors):

- `PROVINCE_SHIPPING`: Ship tinh, `volcano`
- `INNER_CITY_SHIPPING`: Ship noi thanh, `green`
- `STORE_PICKUP`: Tai cua hang, `purple`
- `null`: Chua gan nhan, `default`

`blue` is not used because the order status tag already uses it. Labels and colors live only in the frontend; the backend stores and returns the code.

## Data model

`Order` gets one nullable property:

- `DeliveryType`: `string?`, max length 30.

Schema:

- `AppDbContext` configures `DeliveryType` with `HasMaxLength(30)`.
- `DbBootstrapper` adds the column to existing databases with idempotent SQL, the same way `GreetingCards.ImageUrl` and `OrderImages.ThumbnailUrl` were added:

```sql
ALTER TABLE "Orders" ADD COLUMN IF NOT EXISTS "DeliveryType" character varying(30);
```

- New databases created through `EnsureCreatedAsync()` get the column from the model; the `ALTER TABLE` is then a no-op.
- The column is nullable with no default, so PostgreSQL only updates metadata and does not rewrite the table.
- No index is added. Order volume is small and the filter is always combined with existing indexed status/date filters.
- Existing orders keep `DeliveryType = null`. There is no automatic backfill.

## Create order

Frontend route: `/orders/new`

Backend endpoint: `POST /api/orders`

Request adds:

- Optional delivery type.

Backend behavior:

1. Trims and upper-cases `DeliveryType`.
2. Blank values are stored as `null`.
3. Values outside the allowlist return `400 BadRequest` with "Hình thức giao hàng không hợp lệ.".
4. All other create behavior is unchanged.

Frontend defaults:

- The form shows a colored button-style radio group "Hinh thuc giao hang" near the address field.
- New orders default to `STORE_PICKUP` because the default source is `WALK_IN`.
- Switching the source to `WALK_IN` sets `STORE_PICKUP` when no delivery type is selected. Switching away from `WALK_IN` does not change the selected delivery type.

## Update order

Frontend route: `/orders/[id]` edit mode.

Backend endpoint: `PUT /api/orders/{id}`

Backend behavior:

- `DeliveryType == null` keeps the current value. This is intentional: PWA clients that still run an older cached bundle do not send the field and must not erase the label when they save an order.
- Because of this rule, the update endpoint cannot clear a label back to `null`. Staff correct a wrong label by choosing the right one.
- A non-null value is validated the same way as on create; invalid values return `400 BadRequest`.
- When the value changes, adds log "Hình thức giao hàng thay đổi" with the old code (or `null`) as old value and the new code as new value, next to the existing "Trạng thái thay đổi" log.
- Orders already in `COMPLETED` status stay locked; their delivery type cannot be changed.

Frontend behavior:

- The edit form loads `deliveryType` from the order detail; `null` leaves the radio group unselected.
- The radio group is disabled for `COMPLETED` orders, like the other fields.
- Order history shows the Vietnamese label instead of the raw code for "Hình thức giao hàng thay đổi" logs.

## Flows that do not set a delivery type

These flows are unchanged and create or keep orders with `DeliveryType = null`:

- Public order form (`POST /api/orders/public-request`). Staff set the label while reviewing the `PENDING_APPROVAL` order.
- Bulk import (`POST /api/orders/import-preview`, `POST /api/orders/import`). The Excel template is unchanged.
- Status update (`PATCH /api/orders/{id}/status`).
- Completion payment adjustment requests, order delete, and order image upload/delete.

Dashboard counts, revenue chart, monthly Excel report, and Web Push notifications are unchanged.

## List and filters

Frontend route: `/orders`

Backend endpoints: `GET /api/orders`, `GET /api/orders/paged`

Supported query filters add:

- `deliveryType`:
  - blank: no filter.
  - `PROVINCE_SHIPPING`, `INNER_CITY_SHIPPING`, `STORE_PICKUP`: exact match.
  - `NONE`: orders without a label (`DeliveryType IS NULL`).
  - any other value: compared as-is and returns no rows, consistent with the current `status` filter.

The filter is combined with `keyword`, `status`, and date filters using AND. Paging and sorting are unchanged.

List and detail responses add:

- `deliveryType`: the stored code or `null`.

Frontend list behavior:

- Mobile order cards show the delivery-type tag next to the status tag.
- The desktop table adds a "Giao hang" column next to "Trang thai".
- The filter bar adds a select "Hinh thuc giao" with options: Tat ca, Ship tinh, Ship noi thanh, Tai cua hang, Chua gan nhan (`NONE`).
- Changing the delivery-type filter reloads page 1, the same as changing tab, keyword, or delivery date.
- The selected value is synced to the URL query `deliveryType`, the same way `status` and `deliveryDate` are, so refresh and shared links keep the filter.

## Shared frontend constants

`frontend/utils/orderDeliveryType.ts` exports the option list (`value`, `label`, `color`) and helpers that return the label and color for a code, falling back to "Chua gan nhan" and `default`. Nuxt auto-imports `utils/`, so the three order pages share one definition instead of repeating maps like the current `orderSource` labels.

## Permissions

No new permission key. Creating, updating, viewing, and filtering by delivery type use the existing `orders` access.

## Rollout

1. Deploy the backend first. Startup bootstrap adds the column. The old frontend does not send `deliveryType`, so creates store `null` and updates keep the current value; old clients ignore the extra response field.
2. Deploy the frontend. Devices that still run the old cached bundle keep working until the service worker updates.
3. Rollback: frontend and backend can be reverted independently. The extra column is harmless and needs no reverse script.
4. Back up PostgreSQL before deploying, following the current process. Do not run the app or bootstrap against the production connection string from a development machine.

## Manual backfill (optional)

Not part of the deploy. Run only when an admin decides to, after a backup, and check the row count first:

```sql
SELECT COUNT(*) FROM "Orders"
WHERE "DeliveryType" IS NULL AND "CustomerAddress" = 'Tại cửa hàng';

UPDATE "Orders" SET "DeliveryType" = 'STORE_PICKUP'
WHERE "DeliveryType" IS NULL AND "CustomerAddress" = 'Tại cửa hàng';
```

Province and inner-city shipping are not inferred from free-text addresses.

## Out of scope

- Multiple labels per order, free-form labels, or admin-managed labels/colors.
- A separate `Labels` or `OrderLabels` table.
- Changing the delivery type of `COMPLETED` orders.
- Letting customers choose a delivery type on the public order form.
- Reading the delivery type from Excel import.
- Dashboard or report breakdown by delivery type.
- Shipping fees or address rules based on delivery type.

## Verification

Build and test:

- `dotnet build FlowerShopManagement.sln`
- `dotnet test`
- `npm run build` in `frontend`

Schema:

- Run bootstrap against a local database that already has orders: the column is added and existing data is unchanged.
- Run bootstrap against an empty local database: the column is created from the model.

Acceptance checks:

1. Create an order with each delivery type; the list shows the right label and color on mobile and desktop.
2. A new `WALK_IN` order defaults to `STORE_PICKUP`.
3. Creating an order with an invalid delivery type returns `400` with the Vietnamese message.
4. Existing orders and orders from the public form or import show "Chua gan nhan".
5. Changing the delivery type of a non-completed order writes the "Hình thức giao hàng thay đổi" log with old and new values.
6. `PUT` without `deliveryType` keeps the current label.
7. `COMPLETED` orders cannot change delivery type in the UI or API.
8. Filtering by each delivery type and by `NONE` returns the right orders and combines correctly with tab, keyword, delivery date, and load-more paging.
9. Refreshing or opening a link with `?deliveryType=...` keeps the filter.
10. Dashboard, monthly report, import, public form, and Web Push behave as before.
11. New backend with the old frontend can create and update orders without losing labels.

The repository has no Application test project yet; this feature does not add one. If one is added later, cover delivery-type normalization, validation, and the keep-on-null update rule in `OrderService`.

## Docs to update on implementation

- `docs/order-flow.md`: delivery type in create/update, the `deliveryType` list filter, and list display.
- `docs/business-rules.md`: delivery type rules under "Order rules".
- `docs/project-structure.md`: `frontend/utils/` and `orderDeliveryType.ts`.
- `docs/service-ownership.md`: the shared frontend constants file if ownership is listed per file.
