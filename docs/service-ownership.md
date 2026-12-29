# Service Ownership

## Ownership model

This project is a compact monolith. Ownership is by feature module rather than by independent deployable services.

## Layer ownership

- Domain owns entity state and relationships only.
- Application owns DTOs, business services, repository interfaces, and infrastructure ports.
- Infrastructure owns repository implementations, EF Core persistence, and external/infrastructure integrations.
- API owns HTTP transport, authentication/authorization filters, middleware, and dependency composition.

## Backend ownership

### Auth and users

Owned files:

- `backend/FlowerShop.Api/Controllers/AuthController.cs`
- `backend/FlowerShop.Api/Controllers/UsersController.cs`
- `backend/FlowerShop.Application/Services/AuthService.cs`
- `backend/FlowerShop.Application/Services/UserService.cs`
- `backend/FlowerShop.Application/Repositories/IUserRepository.cs`
- `backend/FlowerShop.Infrastructure/Repositories/UserRepository.cs`
- `backend/FlowerShop.Application/Contracts/IJwtTokenService.cs`
- `backend/FlowerShop.Infrastructure/Identity/JwtTokenService.cs`
- `backend/FlowerShop.Domain/Entities/User.cs`
- `backend/FlowerShop.Application/Dtos/AuthDtos.cs`

Responsibilities:

- Login and current-user identity.
- Password hashing and verification.
- JWT claims and expiration.
- Per-request validation that the JWT subject still maps to an active user.
- Staff account management.
- Screen and action permissions.
- Shared backend permission helpers and `[PermissionAuthorize]` annotation in `backend/FlowerShop.Api/Authorization`.

### Product catalog

Owned files:

- `backend/FlowerShop.Api/Controllers/ProductsController.cs`
- `backend/FlowerShop.Application/Services/ProductService.cs`
- `backend/FlowerShop.Application/Repositories/IProductRepository.cs`
- `backend/FlowerShop.Infrastructure/Repositories/ProductRepository.cs`
- `backend/FlowerShop.Domain/Entities/Product.cs`
- `backend/FlowerShop.Domain/Entities/ProductImage.cs`
- `backend/FlowerShop.Application/Dtos/ProductDtos.cs`
- `backend/FlowerShop.Application/Dtos/ProductResponseDtos.cs`

Responsibilities:

- Product CRUD.
- Product soft delete.
- Multiple image upload and image ordering.
- Primary image selection.
- Product image WebP conversion and thumbnail metadata through shared image processing infrastructure.

### Orders

Owned files:

- `backend/FlowerShop.Api/Controllers/OrdersController.cs`
- `backend/FlowerShop.Application/Services/OrderService.cs`
- `backend/FlowerShop.Application/Services/OrderCodeService.cs`
- `backend/FlowerShop.Application/Repositories/IOrderRepository.cs`
- `backend/FlowerShop.Infrastructure/Repositories/OrderRepository.cs`
- `backend/FlowerShop.Domain/Entities/Order.cs`
- `backend/FlowerShop.Domain/Entities/OrderItem.cs`
- `backend/FlowerShop.Domain/Entities/OrderImage.cs`
- `backend/FlowerShop.Domain/Entities/OrderLog.cs`
- `backend/FlowerShop.Application/Dtos/OrderDtos.cs`
- `backend/FlowerShop.Application/Dtos/OrderResponseDtos.cs`

Responsibilities:

- Order creation/update/delete.
- Anonymous public order-form intake into `PENDING_APPROVAL` orders.
- Status lifecycle.
- Order item calculation.
- Order source tracking.
- Completion payment handling when moving orders to `COMPLETED`.
- Order code generation.
- Order image upload/delete.
- Order image WebP conversion and thumbnail metadata through shared image processing infrastructure.
- Order history logs.
- Customer upsert from order data.

### Customers

Owned files:

- `backend/FlowerShop.Api/Controllers/CustomersController.cs`
- `backend/FlowerShop.Application/Services/CustomerService.cs`
- `backend/FlowerShop.Application/Repositories/ICustomerRepository.cs`
- `backend/FlowerShop.Infrastructure/Repositories/CustomerRepository.cs`
- `backend/FlowerShop.Domain/Entities/Customer.cs`
- `backend/FlowerShop.Application/Dtos/CustomerDtos.cs`

Responsibilities:

- Customer search/create/update.
- Unique customer phone identity.
- Customer lookup for quick order creation.

### Cash transactions and dashboard

Owned files:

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

Responsibilities:

- Income/expense records.
- Date/type filtering.
- Dashboard order period stats.
- Monthly revenue, income, expense, estimated profit.
- Selected-month dashboard order status report and Excel export.
- `dashboard-finance` permission-gated access to dashboard finance totals, revenue chart, and report export.
- `cash-transactions` permission-gated access to cash transaction CRUD.

### Attendance

Owned files:

- `backend/FlowerShop.Api/Controllers/AttendanceController.cs`
- `backend/FlowerShop.Application/Services/AttendanceService.cs`
- `backend/FlowerShop.Application/Repositories/IAttendanceRepository.cs`
- `backend/FlowerShop.Infrastructure/Repositories/AttendanceRepository.cs`
- `backend/FlowerShop.Domain/Entities/Attendance.cs`
- `backend/FlowerShop.Application/Dtos/AttendanceDtos.cs`

Responsibilities:

- Staff attendance CRUD.
- Employee/date uniqueness for non-deleted records.
- Backend calculation of worked minutes.
- Soft delete of attendance rows.
- Monthly attendance report by employee.

### Database bootstrap

Owned files:

- `backend/FlowerShop.Infrastructure/Persistence/AppDbContext.cs`
- `backend/FlowerShop.Infrastructure/Persistence/DbBootstrapper.cs`
- `backend/FlowerShop.Infrastructure/Persistence/DbSeeder.cs`

Responsibilities:

- DbSet registration.
- EF model config.
- Startup schema creation/patching.
- Default seed data.

### Dependency composition

Owned files:

- `backend/FlowerShop.Application/DependencyInjection.cs`
- `backend/FlowerShop.Infrastructure/DependencyInjection.cs`
- `backend/FlowerShop.Api/Program.cs`

Responsibilities:

- Register Application contracts.
- Bind Infrastructure implementations and PostgreSQL persistence.
- Keep concrete infrastructure construction out of controllers.

## Frontend ownership

### App shell and auth

Owned files:

- `frontend/layouts/default.vue`
- `frontend/stores/auth.ts`
- `frontend/middleware/auth.ts`
- `frontend/composables/useApi.ts`
- `frontend/pages/login.vue`

Responsibilities:

- Login/logout.
- Token persistence.
- Axios Authorization header.
- 401 redirect behavior (session invalidation is detected on the next API call; there is no `/auth/me` polling).
- Permission-filtered navigation.
- Shared frontend permission checks through `frontend/composables/useAuthorize.ts`.

### Feature pages

Owned files:

- Dashboard: `frontend/pages/dashboard.vue`
- Products: `frontend/pages/products.vue`
- Orders list/create/detail: `frontend/pages/orders/index.vue`, `frontend/pages/orders/new.vue`, `frontend/pages/orders/[id].vue`
- Customers: `frontend/pages/customers.vue`
- Cash transactions: `frontend/pages/cash-transactions.vue`
- Attendance: `frontend/pages/attendance.vue`
- Users: `frontend/pages/users.vue`

Responsibilities:

- User-facing admin workflows.
- Local page state and validation.
- Mapping UI form state to backend API payloads.
- Displaying backend validation errors.

### Styling

Owned file:

- `frontend/assets/css/main.css`

Responsibilities:

- Global theme variables.
- Desktop/mobile layout behavior.
- Reusable feature-specific CSS classes.

## Integration ownership

### Frontend-to-backend API

Owned files:

- `frontend/composables/useApi.ts`
- Backend controllers under `backend/FlowerShop.Api/Controllers`

Rules:

- Frontend public API base comes from `NUXT_PUBLIC_API_BASE`.
- Frontend public asset base comes from `NUXT_PUBLIC_ASSET_BASE`.
- Backend CORS allowed origins come from `Cors:AllowedOrigins` with local defaults.

### Uploaded files

Owned files:

- `backend/FlowerShop.Application/Contracts/IImageProcessingService`
- `backend/FlowerShop.Infrastructure/Storage/ImageProcessingService.cs`
- `backend/FlowerShop.Application/Services/ImageMigrationService.cs`
- `backend/FlowerShop.Infrastructure/Jobs/ImageMigrationJob.cs`
- Backend static file setup in `Program.cs`
- Docker volume `./docker-data/uploads:/app/wwwroot/uploads`

Rules:

- Backend stores full image paths in `ImageUrl` and list-thumbnail paths in `ThumbnailUrl`.
- Frontend displays images by prefixing paths with asset base.
- List screens should prefer `ThumbnailUrl`; detail screens should keep using `ImageUrl`.
- Physical cleanup is not implemented.

## Cross-module ownership cautions

- Orders own customer upsert side effects when orders are created or updated.
- Products provide primary images used by order item responses and order list previews.
- Dashboard reads both orders and cash transactions.
- User permissions affect both backend destructive actions and frontend navigation.

- API controllers are HTTP/auth/logging adapters over Application services.
- Application services own business rules and call repository interfaces.
- Infrastructure repositories own all feature EF Core queries and persistence operations.

### Greeting cards

Owned backend files:

- `backend/FlowerShop.Domain/Entities/GreetingCard.cs`
- `backend/FlowerShop.Application/Contracts/IGreetingCardService.cs`
- `backend/FlowerShop.Application/Services/GreetingCardService.cs`
- `backend/FlowerShop.Application/Repositories/IGreetingCardRepository.cs`
- `backend/FlowerShop.Infrastructure/Repositories/GreetingCardRepository.cs`
- `backend/FlowerShop.Api/Controllers/GreetingCardsController.cs`

Owned frontend files:

- `frontend/pages/greeting-cards/index.vue`
- `frontend/pages/greeting-cards/new.vue`
- `frontend/pages/greeting-cards/[id].vue`
- `frontend/pages/card/[token].vue`
- `frontend/components/GreetingCardEditor.vue`
- `frontend/middleware/greeting-cards.ts`
- `frontend/assets/fonts/Allura.ttf`, `frontend/assets/fonts/Allura-OFL.txt`, `frontend/assets/css/main.css`
- `gateway/nginx.conf`, `frontend/nginx.conf` (exact card-route proxy and access-log policy)

Responsibilities:

- Staff create/edit/activate/revoke individual greeting cards, associate an optional order, and export a QR/link.
- The public page resolves one card by a high-entropy token and exposes only the presentation DTO, including the optional uploaded photo URL.
- Staff image uploads use the shared ImageSharp WebP pipeline, are capped at 10 MB, and may be replaced or removed.
- QR generation stays in the browser; the API does not render or store QR images.
- Public tokens are redacted from HTTP request-path logs.
- The feature uses an additive PostgreSQL table; no existing order or customer rows are modified.
