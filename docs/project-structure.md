# Project Structure

## Repository root

- `AGENTS.md`: operational memory and working rules for agents.
- `README.md`: basic project description and run instructions.
- `FlowerShopManagement.sln`: Visual Studio solution for backend.
- `docker-compose.yml`: runs backend API and frontend.
- `.env.example`: production Docker Compose environment template.
- `gateway/nginx.conf`: public Docker gateway for `tiemhoahihi.ddns.net`, routing Certbot HTTP-01 challenges, HTTP-to-HTTPS redirects, `/api`, `/uploads`, and `/hangfire` before all other routes go to frontend.
- `backend/FlowerShop.Domain`: domain entities.
- `backend/FlowerShop.Application`: DTOs, business services, repository interfaces, and infrastructure ports.
- `backend/FlowerShop.Infrastructure`: EF Core and infrastructure integrations.
- `backend/FlowerShop.Infrastructure.Tests`: xUnit tests for infrastructure services such as image processing.
- `backend/FlowerShop.Api`: ASP.NET Core HTTP presentation/composition root.
- `frontend`: Nuxt frontend.
- `docs`: long-term project memory.

## Backend structure

`backend/FlowerShop.Domain`

- `FlowerShop.Domain.csproj`: dependency-free domain project.
- `Entities`: `User`, `Customer`, `Product`, `ProductImage`, `Order`, `OrderItem`, `OrderImage`, `OrderLog`, `OrderCompletionPaymentAdjustmentRequest`, `CashTransaction`, `Attendance`, and `PushSubscription`.

`backend/FlowerShop.Application`

- `FlowerShop.Application.csproj`: references Domain.
- `Dtos`: request/response contracts grouped by feature.
- `Services`: business use cases for auth/users, products, orders, customers, cash transactions, dashboard, attendance, and push subscriptions.
- `Repositories`: persistence interfaces and query parameter/result models.
- `Contracts/IJwtTokenService.cs`, `IOrderImportService.cs`, `IWebPushService.cs`, `IFileStorage.cs`, `IPasswordService.cs`, `IDatabaseInitializer.cs`: infrastructure ports.
- `Contracts/IFeatureServices.cs`: service interfaces consumed by API controllers.
- `Dtos/PagingDtos.cs`: shared paged response contract used by large admin list endpoints.
- `Common/BusinessTime.cs`: Vietnam-local business date helper.
- `DependencyInjection.cs`: Application registration entry point.

`backend/FlowerShop.Infrastructure`

- `FlowerShop.Infrastructure.csproj`: references Application and Domain.
- `Persistence/AppDbContext.cs`: EF Core PostgreSQL context used only by Infrastructure.
- `Persistence/DbBootstrapper.cs`, `DbSeeder.cs`: startup schema creation and seed data.
- `Persistence/Migrations`: EF Core migrations and model snapshot.
- `Repositories`: EF Core repository implementations for each feature.
- `Identity/JwtTokenService.cs`: JWT implementation.
- `Identity/PasswordService.cs`: password hashing implementation.
- `Imports/OrderImportService.cs`: ClosedXML import implementation.
- `Notifications/WebPushService.cs`: Web Push implementation.
- `Storage/LocalFileStorage.cs`: local upload storage implementation.
- `DependencyInjection.cs`: PostgreSQL and infrastructure service registration.

`backend/FlowerShop.Api`

- `Program.cs`: HTTP composition root, middleware, auth, CORS, static files, Hangfire, and database bootstrap invocation.
- `appsettings.json`: PostgreSQL connection, JWT settings, logging, Hangfire dashboard defaults, and local Web Push VAPID defaults.
- `Dockerfile`: .NET 8 multi-project build and runtime image.
- `FlowerShop.Api.csproj`: references Application, Domain, and Infrastructure.
- `Controllers`
  - `AuthController.cs`: login and current-user APIs.
  - `UsersController.cs`: staff account CRUD and permission enforcement for user management.
  - `ProductsController.cs`: product CRUD, product image upload/delete, product soft delete.
  - `OrdersController.cs`: order CRUD, status updates, order images, order logs, customer upsert.
  - `CustomersController.cs`: customer search/create/update.
  - `CashTransactionsController.cs`: income/expense CRUD.
  - `AttendanceController.cs`: staff attendance CRUD, date filtering, paging, and monthly reports.
  - `DashboardController.cs`: order and finance summaries.
  - `OrdersController.cs` also exposes the anonymous public order-form submission endpoint.
  - `PushSubscriptionsController.cs`: authenticated browser push-subscription save/remove endpoints.
- `Middleware`
  - `RequestResponseLoggingMiddleware.cs`: Serilog-based API request/response logging with trace IDs.
- `Contracts/OrderFormRequests.cs`: HTTP-only multipart request models; uploaded files are adapted to Application stream contracts.
- `wwwroot/uploads`
  - Runtime upload root for product and order images. `Program.cs` creates `wwwroot` at startup, and upload handlers create feature subfolders as needed.
- `backend/FlowerShop.Infrastructure/Storage/ImageProcessingService.cs`: ImageSharp-based WebP conversion, resize, thumbnail generation, and upload-path validation.
- `backend/FlowerShop.Infrastructure/Jobs/ImageMigrationJob.cs`: Hangfire job wrapper for legacy thumbnail migration.
- `backend/FlowerShop.Application/Services/ImageMigrationService.cs`: batch/idempotent thumbnail migration orchestration.
- `backend/FlowerShop.Infrastructure/Repositories/ImageMigrationRepository.cs`: EF Core batch queries and thumbnail updates for migrated image rows.

Ignored/generated backend folders:

- `bin`
- `obj`
- Old local SQLite files such as `flowershop.db`, `flowershop.db-shm`, `flowershop.db-wal`.
- Production Docker persistence folders such as `docker-data/database` and `docker-data/uploads`.

## Frontend structure

`frontend`

- `nuxt.config.ts`: SPA config, runtime env, modules, strict TypeScript.
- `package.json`: npm scripts and dependencies.
- `Dockerfile`: Nuxt static generation image with Nginx runtime.
- `nginx.conf`: Nginx static file server config with SPA route fallback.
- `app.vue`: app root.
- `assets/css/main.css`: global layout, responsive, and feature styles.
- `composables/useApi.ts`: Axios client with token and 401 handling.
- `composables/useImageCompression.ts`: browser-side JPEG/HEIC/HEIF resize and compression before image uploads.
- `utils/orderDeliveryType.ts`: Nuxt auto-imported delivery-type options/labels/colors shared by the order pages.
- `stores/auth.ts`: Pinia auth state/actions.
- `middleware/auth.ts`: route guard.
- `layouts/default.vue`: admin shell and permission-filtered navigation.
- `service-worker/sw.ts`: custom PWA service worker for push and notification click handling.
- `plugins/antd.ts`: Ant Design Vue plugin registration.
- `public/pwa-192x192.png`, `public/pwa-512x512.png`, `public/maskable-512x512.png`: PWA install icons.
- `public/templates/import-order-template.xlsx`: downloadable bulk-import template for orders.
- `pages`
  - `login.vue`: login screen.
  - `dashboard.vue`: summaries and revenue chart table.
  - `dat-hoa.vue`: public customer order form that submits `PENDING_APPROVAL` orders.
  - `products.vue`: product management and image management.
  - `customers.vue`: customer management.
  - `cash-transactions.vue`: income/expense management.
  - `attendance.vue`: staff attendance list, create/edit/delete, filters, paging, and monthly report.
  - `users.vue`: account and screen-permission management.
  - `orders/index.vue`: order list, filters, status updates, delete, and bulk import preview/import UI.
  - `orders/new.vue`: order creation.
  - `orders/[id].vue`: order detail, edit, upload images, history, and completion-payment adjustment requests.

Ignored/generated frontend folders:

- `node_modules`
- `.nuxt`
- `.output`

## Documentation structure

- `docs/architecture.md`: system design and integration overview.
- `docs/project-structure.md`: repository map.
- `docs/coding-conventions.md`: implementation conventions.
- `docs/business-rules.md`: cross-domain business rules.
- `docs/service-ownership.md`: ownership of modules and data.
- `docs/order-flow.md`: order lifecycle details.
- `docs/product-flow.md`: product catalog and image behavior.
- `docs/customer-flow.md`: customer rules and upsert behavior.
- `docs/payment-flow.md`: deposits, cash transactions, and dashboard finance logic.
- `docs/attendance-flow.md`: staff attendance CRUD and monthly report behavior.

Greeting card feature additions:

- `Domain/Entities/GreetingCard.cs`: greeting-card data and lifecycle fields.
- `Application/Dtos/GreetingCardDtos.cs`, `Contracts/IGreetingCardService.cs`, `Repositories/IGreetingCardRepository.cs`, `Services/GreetingCardService.cs`: feature contracts and business rules.
- `Infrastructure/Repositories/GreetingCardRepository.cs`: EF Core queries and persistence.
- `Api/Controllers/GreetingCardsController.cs`: authenticated admin API and anonymous token-based public read API.
- `DbBootstrapper` creates the additive `GreetingCards` table/indexes and optional image columns idempotently for existing PostgreSQL databases.
- Frontend admin routes live in `pages/greeting-cards`; the recipient route is `pages/card/[token].vue` and deliberately has no auth middleware. The bundled Vietnamese Dancing Script font lives under `assets/fonts`.
