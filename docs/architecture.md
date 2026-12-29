# Architecture

## Purpose

Flower Shop Management System is an internal admin application for a flower shop. It supports product catalog management, order creation and tracking, customer lookup, cash transaction tracking, staff attendance, staff accounts, and dashboard summaries.

## System shape

The system is a frontend application plus a Clean Architecture backend:

- `backend/FlowerShop.Domain`: enterprise/domain entities with no project dependencies.
- `backend/FlowerShop.Application`: DTOs, use-case contracts, persistence abstraction, and application registration.
- `backend/FlowerShop.Infrastructure`: EF Core PostgreSQL, database bootstrap, JWT, imports, order-code generation, and Web Push.
- `backend/FlowerShop.Api`: ASP.NET Core 8 HTTP presentation and composition root.
- `frontend`: Nuxt 3 SPA admin UI.

The frontend talks to the backend over HTTP JSON APIs under `/api`. Images are uploaded to the backend as multipart form data and served back as static files from `/uploads/...`. The repo now also includes a public customer order form route that posts directly to an anonymous order endpoint.

## Backend architecture

Backend dependency direction is:

```text
FlowerShop.Domain <- FlowerShop.Application <- FlowerShop.Infrastructure
                          ^
                          |
                    FlowerShop.Api
```

- `FlowerShop.Domain` contains persistence-ignorant entity POCOs.
- `FlowerShop.Application` owns API-neutral DTOs, business services, repository interfaces, validators/business validation, and infrastructure ports such as `IJwtTokenService`, `IOrderImportService`, `IFileStorage`, and `IWebPushService`.
- Controllers stay thin and delegate use cases to Application services. Application services depend on repository interfaces only. EF Core query/write logic lives in Infrastructure repository implementations.
- `FlowerShop.Infrastructure.DependencyInjection` registers PostgreSQL and infrastructure implementations.
- `FlowerShop.Api/Program.cs` wires controllers, Swagger, JWT Bearer auth, CORS, static file serving, Application, and Infrastructure.
- `Program.cs` configures Serilog as the application logger and writes structured logs to Console/Debug with `TraceId` in the output template.
- `Middleware/RequestResponseLoggingMiddleware.cs` logs API request start, response completion, elapsed time, status code, and exception paths for `/api` requests.
- `FlowerShop.Application/Common/BusinessTime.cs` centralizes Vietnam business-date calculations so order codes and dashboard periods stay on `UTC+07:00`.
- DTOs are C# records under `FlowerShop.Application/Dtos`.
- Database entities are POCO classes under `FlowerShop.Domain/Entities`.
- Infrastructure services include:
  - `JwtTokenService` creates JWTs.
  - `PasswordService` wraps ASP.NET Core password hashing.
  - `OrderImportService` parses Excel imports, normalizes legacy spreadsheet rows, and generates error workbooks for failed previews.
  - `WebPushService` sends VAPID-based browser push notifications for new orders and cleans up invalid subscriptions.
  - `ImageProcessingService` converts product/order uploads to WebP, resizes originals to a maximum 1920 pixels, and writes 300 pixel WebP thumbnails beside the original files.
  - `LocalFileStorage` remains available as a filesystem storage port, but product/order image uploads now use the image processing pipeline.
  - `ImageMigrationService` and `ImageMigrationJob` migrate legacy image rows by generating missing thumbnails in batches through Hangfire.

Application `OrderCodeService` owns daily order-code calculation and reads the latest code through `IOrderRepository`. Concrete PostgreSQL configuration, `AppDbContext`, and all EF Core queries remain isolated in Infrastructure.

## Frontend architecture

Frontend is a Nuxt SPA:

- `nuxt.config.ts` sets `ssr: false`, TypeScript strict mode, public API/asset base URLs, Pinia, Ant Design Vue reset CSS, and app metadata.
- Production Docker builds the Nuxt frontend as a static SPA with `nuxi generate` and serves it through Nginx. `NUXT_PUBLIC_API_BASE` and `NUXT_PUBLIC_ASSET_BASE` are build args, so changing them requires rebuilding the frontend image.
- The frontend is configured as an installable PWA through `@vite-pwa/nuxt`, with manifest metadata, PNG icons in `frontend/public`, and a custom service worker in `frontend/service-worker/sw.ts` for background push notifications.
- `composables/useApi.ts` creates an Axios client and attaches the JWT token from `localStorage`.
- `stores/auth.ts` owns login/logout, token, and current user profile state.
- `middleware/auth.ts` redirects unauthenticated users to `/login`.
- `layouts/default.vue` renders the application shell, navigation, user menu, permission-filtered menu items, and the push-notification bell used to subscribe/unsubscribe the current browser.
- Feature pages live directly under `pages/`. The public customer order form uses `layout: false` so it renders outside the authenticated admin shell.

## Data architecture

The database is PostgreSQL with EF Core.

Important notes:

- Infrastructure `AppDbContext` defines DbSets/model relationships and is consumed only by Infrastructure persistence/bootstrap/repository code.
- Startup calls `DbBootstrapper.InitializeAsync`.
- `DbBootstrapper` runs `EnsureCreatedAsync` against PostgreSQL, then seeds default data.
- Primary keys are created by EF Core conventions on each entity `Id`; `AppDbContext` also defines uniqueness constraints such as usernames, customer phone numbers, order codes, push endpoints, and active attendance uniqueness.
- `DbBootstrapper` creates PostgreSQL performance indexes with `CREATE INDEX IF NOT EXISTS` so migrated databases receive the same indexes as newly created databases. The main indexed paths cover order delivery/status/date filters, product active/updated lists, cash transaction date/type lists, attendance date/employee lists, and child-table foreign keys used by list/detail includes.
- Older SQLite EF migration files still exist in Infrastructure history, but the current startup path does not run those SQLite migrations. Existing SQLite production data must be copied into PostgreSQL through a separate data migration before switching production traffic.
- Local development reads `ConnectionStrings:DefaultConnection` from `backend/FlowerShop.Api/appsettings.json`; override it with environment variable `ConnectionStrings__DefaultConnection` to point at a local PostgreSQL instance.
- Docker API connects to a PostgreSQL server installed directly on the host through `host.docker.internal`/`host-gateway` by default. The connection is built from `POSTGRES_HOST`, `POSTGRES_PORT`, `POSTGRES_DB`, `POSTGRES_USER`, and `POSTGRES_PASSWORD` in `.env`.
- Production API container sets `TZ=Asia/Ho_Chi_Minh` and installs `tzdata` so application logs and `DateTime.Now`-style container-local timestamps follow Vietnam time.

## Authentication and authorization

Backend uses JWT Bearer:

- Login endpoint: `POST /api/auth/login`.
- Current user endpoint: `GET /api/auth/me`.
- JWT claims include subject user id, username, role, full name, and a comma-separated `permissions` claim.
- After JWT signature/lifetime validation, `JwtBearerEvents.OnTokenValidated` checks the subject user id against the database and rejects tokens for deleted or inactive accounts.
- Most controllers have `[Authorize]`.
- `AuthController.Login` is `[AllowAnonymous]`.

Authorization is mixed:

- Any authenticated user can read many admin APIs.
- Some destructive/user-management actions check permissions in controller helper methods.
- Attendance update and delete use separate `attendance-edit` and `attendance-delete` action permissions; `Staff` attendance creation is bound to the current JWT user id.
- `Role == "Admin"` bypasses permission checks.
- Frontend filters navigation by `user.permissions`, but backend remains the source of enforcement for sensitive actions.
- The authenticated layout no longer polls `/api/auth/me`; frontend session cleanup relies on the shared Axios response interceptor clearing Pinia and local storage when any authenticated API call returns `401`.

## Static files and uploads

The backend creates `wwwroot` at startup before enabling static files, so a fresh clone can run even when the empty directory is not present in git. It then enables static files from `wwwroot` and saves uploads under:

- Product images: `wwwroot/uploads/products`.
- Order images: `wwwroot/uploads/orders`.

The API stores image URLs like `/uploads/products/<guid>.webp` and thumbnail URLs like `/uploads/products/<guid>_thumb.webp`; the frontend prefixes both with `NUXT_PUBLIC_ASSET_BASE`. New uploads are converted with SixLabors ImageSharp: original WebP max dimension 1920 at quality 80, thumbnail WebP max 300x300 at quality 75. Legacy `ImageUrl` values are not changed.

Legacy thumbnail migration is handled by Hangfire job `ImageMigrationJob.RunAsync`. It scans `Products`, `ProductImages`, and `OrderImages` rows that have `ImageUrl` and no `ThumbnailUrl`, processes them in batches of 100, skips missing files, logs progress, and updates only `ThumbnailUrl`. The job is idempotent and can be enqueued manually, for example with `BackgroundJob.Enqueue<ImageMigrationJob>(job => job.RunAsync(CancellationToken.None))`. Startup also registers recurring job id `image-thumbnail-migration` with `Cron.Never()` so admins can trigger it manually from the Hangfire Dashboard at `/hangfire` without it running on a schedule.

Current delete endpoints remove image database rows but do not remove physical files from disk.
Upload/import flows add application logs around file metadata, validation results, and database writes so request traces can be followed end to end.
Multipart uploads are limited to 50 MB per request in both the public Nginx gateway and ASP.NET Core form parsing. This accommodates normal multi-image uploads from phone cameras, including larger iPhone photos, while keeping an explicit request-size ceiling.
The frontend compresses large JPEG/HEIC/HEIF camera photos before upload through a shared browser-canvas composable, reducing mobile data usage and converting supported iPhone photos to browser-friendly JPEG files.

Completed-order payment corrections use a separate approval workflow instead of reopening the order: staff create an adjustment request against the recorded completion payment amount, and only `Admin` can approve or reject it. Approval updates `CompletionPaymentAmount` and `TotalPaidAmount` directly on the order while keeping the completed-status edit lock intact.
Public customer order submissions reuse the same `Orders` table and upload storage instead of a separate lead/request model. The backend creates them as `PENDING_APPROVAL` orders with a placeholder item so staff can finish pricing and delivery details during review.

## API pattern

- Controllers are routed with `[Route("api/[controller]")]`.
- `CashTransactionsController` also exposes `[Route("api/cash-transactions")]`.
- JSON APIs use request/response DTOs except `CashTransactionsController`, which returns entity instances directly.
- Large admin lists expose paged variants returning `{ items, total, page, pageSize }` so the frontend can avoid loading every row. Current paged list endpoints are `GET /api/products/paged`, `GET /api/orders/paged`, and `GET /api/cash-transactions/paged`.
- Create/update product and image upload endpoints use multipart form data.
- Errors are mostly plain string `BadRequest`/`Unauthorized` messages in Vietnamese.

## Integrations

There are no external payment gateways, message buses, queues, webhooks, or third-party business APIs in the current code. Current integrations are:

- Browser push services through the standard Web Push protocol with VAPID keys.
- Browser frontend to backend REST APIs.
- Local filesystem static upload storage.
- Docker Compose service wiring with a public Nginx gateway.

Production Web Push configuration comes from `WEB_PUSH_SUBJECT`, `WEB_PUSH_PUBLIC_KEY`, and `WEB_PUSH_PRIVATE_KEY` in `.env`. Docker Compose passes the same public key into the frontend build and backend runtime so browser subscriptions and signed delivery requests cannot drift. `WEB_PUSH_SUBJECT` defaults to the public HTTPS site URL because Apple Web Push rejects invalid VAPID JWT identity values.

## Build and run

Backend local:

```powershell
dotnet run --project backend/FlowerShop.Api/FlowerShop.Api.csproj --launch-profile http
```

Frontend local:

```powershell
cd frontend
npm install
npm run dev
```

Docker:

```powershell
docker compose up --build
```

For production Docker runs, copy `.env.example` to `.env`, set `JWT_KEY`, PostgreSQL connection variables, public frontend/API URLs, ports, and persistent upload storage. The API container connects to the host-installed PostgreSQL server and serves uploads from `/app/wwwroot/uploads`; `docker-compose.yml` bind-mounts uploads from:

- `${FLOWERSHOP_UPLOADS_DIR:-./docker-data/uploads}` to `/app/wwwroot/uploads`.

Back up PostgreSQL and the uploads folder together. SQLite backup files from the previous deployment should be kept until the PostgreSQL migration has been verified.

The frontend container is Nginx-based and serves generated static files on port `3100`. Its Nginx config also proxies `/api`, `/uploads`, and `/hangfire` to the API container on port `5181`, keeping browser traffic on one public origin. It uses SPA fallback routing so refreshing `/orders`, `/products`, or other Nuxt routes returns `index.html`.

Coolify deployment uses only the `api` and `frontend` Compose services; the legacy root `gateway/` configuration is retained for reference but is not part of the Coolify Compose stack. Neither service publishes host ports. Coolify/Traefik should attach the public HTTPS domain to `frontend` on internal port `3100`; the frontend Nginx proxies `/api`, `/uploads`, and `/hangfire` to `api:5181`. The API is not exposed as a separate public service. The API connects to PostgreSQL installed on the VPS through `host.docker.internal:5432` and stores uploads in the host bind mount `${FLOWERSHOP_UPLOADS_DIR:-./docker-data/uploads}`.

Default URLs:

- Gateway: `https://tiemhoahihi.ddns.net`
- Backend API through gateway: `https://tiemhoahihi.ddns.net/api`
- Frontend through gateway: `https://tiemhoahihi.ddns.net`

The backend CORS allowlist includes the configured `FRONTEND_PUBLIC_URL` plus localhost development origins. For same-origin production requests, CORS is generally not needed by the browser, but the configured origin remains useful for allowed development and alternate frontend origins.

## Test strategy

`backend/FlowerShop.Infrastructure.Tests` contains xUnit coverage for `ImageProcessingService`, including WebP conversion, thumbnail generation, missing files, corrupt files, and invalid upload paths. Broader verification still relies on build/run checks and manual UI/API testing.

## Greeting cards

- Admin users with `greeting-cards` permission create private digital greeting cards and associate an optional order.
- Each activated card receives a cryptographically random public token; QR codes encode `/card/{token}` and never expose the database id.
- Public card reads return only recipient-facing fields. Draft, revoked, unknown, and expired tokens do not return card content.
- Greeting messages are plain text and rendered without HTML. Optional background audio is supplied as an HTTPS URL and starts only after recipient interaction. Staff may upload an optional greeting photo; it is processed to WebP in `/uploads/greeting-cards/` and exposed to the public card only.
- Schema is additive: `GreetingCards` is created idempotently by the bootstrapper. Do not run bootstrap/migrations against a live environment as part of local implementation checks.
- Public card tokens are redacted by API request logs; exact token-bearing routes have access logging disabled at the gateway and frontend Nginx.
