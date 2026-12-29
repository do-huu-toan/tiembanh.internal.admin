# Coding Conventions

## Backend conventions

- Keep dependency direction: Domain has no project references; Application references Domain; Infrastructure references Application and Domain; API references Application and Infrastructure as composition root.
- Domain must not reference ASP.NET Core, EF Core, configuration, logging, or Infrastructure.
- Application contracts must not expose HTTP types such as `IFormFile`; adapt HTTP uploads to `Stream`-based contracts in API.
- Controllers depend on Application service interfaces and must not execute EF Core queries or inject `AppDbContext`.
- Application services own business logic and depend on repository interfaces under `FlowerShop.Application/Repositories`.
- Repository implementations live under `FlowerShop.Infrastructure/Repositories`; only Infrastructure may use `AppDbContext` or EF Core.
- Register implementations in `FlowerShop.Infrastructure/DependencyInjection.cs`; call `AddApplication()` and `AddInfrastructure()` from API `Program.cs`.
- Use C# nullable reference types and implicit usings in every backend project.
- Keep controller route pattern `[Route("api/[controller]")]` unless preserving an existing explicit route such as `api/cash-transactions`.
- Preserve route, payload, status-code, validation message, and database behavior when moving use cases between layers.
- Use async EF Core calls.
- Use `AsNoTracking()` for read-only queries.
- Use DTO records for request/response contracts.
- Use entity POCOs for persisted data.
- Set timestamps with `DateTime.UtcNow` for created/updated values in most write paths.
- Use `BusinessTime.GetVietnamToday()` / `BusinessTime.GetVietnamNow()` for business-local day boundaries such as dashboard periods and daily order-code prefixes.
- Decimal money values use `decimal` and EF precision `18,2`.
- Return plain string validation messages for existing validation errors.
- Use Vietnamese user-facing error/success text where the existing code does.
- Backend logging is configured in `Program.cs` with Serilog Console/Debug sinks. Keep the shared output template with `TraceId` unless there is an explicit logging-format change request.
- API request/response tracing is handled by `RequestResponseLoggingMiddleware`; prefer adding focused business logs in write paths (upload/import/status changes) instead of dumping request bodies.
- Permission-protected backend actions should use `[PermissionAuthorize("<permission-key>")]` from `FlowerShop.Api.Authorization` instead of inline permission checks. Use `PermissionHelper.CanAccess(User, "<permission-key>")` only for conditional data shaping, such as partially hiding dashboard fields.

## Backend naming patterns

- Entity names are singular: `Order`, `Product`, `Customer`.
- DbSet names are plural: `Orders`, `Products`, `Customers`.
- Application DTO records use suffixes:
  - `Request` for input.
  - `Response` for output.
  - `UpsertRequest` for create/update shared input.
- Business services use Application interface + Application implementation:
  - `I<Domain>Service`
  - `<Domain>Service`
- Persistence uses Application repository interface + Infrastructure implementation:
  - `I<Domain>Repository`
  - `<Domain>Repository`

## Frontend conventions

- Nuxt pages use `<script setup lang="ts">`.
- Pages that require login call:

```ts
definePageMeta({
  middleware: ['auth']
})
```

- API calls go through `useApi()`.
- Auth state goes through `useAuthStore()`.
- Frontend permission checks go through `useAuthorize().canPermission(...)`; avoid repeating role/permission logic in pages or layouts.
- Ant Design Vue components are the standard UI building blocks.
- Page state is usually local `ref`/`reactive` state in the page component.
- Money formatting uses `toLocaleString('vi-VN')` and displays `VNĐ`.
- Cash transaction datetime inputs are displayed and parsed as Hanoi time with IANA timezone `Asia/Ho_Chi_Minh`.
- Uploaded images use frontend `FormData` and backend multipart endpoints.
- Image pickers should declare `accept="image/*"` for phone photo-library/camera compatibility, and upload UIs should surface HTTP `413` as the shared 50 MB multipart-request limit.
- Before upload, JPEG/HEIC/HEIF camera photos go through `frontend/composables/useImageCompression.ts`: the browser resizes them to at most 1920 pixels on the longest edge and emits JPEG at 82% quality only when the result is smaller. Unsupported decode/compression falls back to the original file.
- Runtime asset URLs are composed from `useRuntimeConfig().public.assetBase` plus the backend image path.
- Login forms must not prefill default usernames or passwords; use placeholders only to avoid exposing sample credentials in the UI.
- Production frontend Docker builds a static Nuxt SPA with `npm run generate` and serves it with Nginx; public API/asset base values are build-time args, not runtime container env.
- Frontend Docker builds pass `NODE_OPTIONS` from `FRONTEND_BUILD_NODE_OPTIONS` and default to `--max-old-space-size=2048` to avoid Nuxt/Vite heap exhaustion during static generation.
- Frontend Nginx must avoid absolute/port redirects so the internal port `3000` is never exposed when traffic enters through the public gateway on port `80`.
- Frontend Nginx route fallback must check `$uri/index.html` before `$uri` so extensionless SPA routes like `/orders` and `/dashboard` do not trigger directory slash redirects.
- Frontend Nginx should send `no-store` headers for HTML/SPA routes to avoid stale cached redirects or stale app shells; hashed `/_nuxt/` assets can keep long immutable cache headers.
- PWA configuration lives in `nuxt.config.ts` using `@vite-pwa/nuxt`; keep manifest metadata, service worker strategy, manifest head link `/manifest.webmanifest`, and icon paths in sync with files under `frontend/public`.
- Web Push browser-subscription UX lives in `layouts/default.vue`, while background notification behavior lives in `frontend/service-worker/sw.ts`; when changing push behavior, keep the frontend VAPID public key and backend `WebPush` config aligned.
- Validation attributes on positional DTO records must target constructor parameters, for example `[param: Required]`, because ASP.NET Core rejects validation metadata placed on generated record properties.
- When reading the JWT subject from `HttpContext.User`, use `ClaimTypes.NameIdentifier` and optionally fall back to `JwtRegisteredClaimNames.Sub`; the default JWT bearer handler maps the incoming `sub` claim to the name-identifier claim type.

## Frontend route and permission conventions

Navigation keys match permission keys:

- `dashboard`
- `dashboard-finance`
- `products`
- `orders`
- `cash-transactions`
- `customers`
- `attendance`
- `users`
- `greeting-cards`

Additional action permissions:

- `orders-delete`
- `attendance-edit`
- `attendance-delete`
- `users-delete`

Admin users see all menu items. If permissions are empty, layout currently also shows all menu items.

## CSS conventions

- Global CSS lives in `frontend/assets/css/main.css`.
- Theme values use CSS custom properties under `:root`.
- Main layout classes include `app-shell`, `sidebar`, `header-bar`, `content-area`, `page-stack`, `page-title`.
- Responsive behavior is managed with a `max-width: 768px` media query.
- Desktop/mobile variants use classes like `desktop-only`, `mobile-only`, `desktop-table`, `mobile-list`.
- Cards generally use Ant Design Vue `a-card` with project-level border radius and shadow overrides.
- Tiệm Hoa Hihi UI uses ivory background `#FDFBF7`, sage accent `#8A9A86`, charcoal text `#2C3E50`, and sans-serif stack preferring Inter/Be Vietnam Pro.
- Mobile layouts must reset Ant Layout min-width/flex behavior, hide desktop sidebars/actions, keep content full-width, and use feature page classes for dense screens such as `order-management-page`.
- On mobile, filter controls that use Ant Design Vue `addon-before` labels should stack the addon above the input so date/filter labels do not collide with the input text.
- Use plain `a-input.search-input` for compact search fields instead of `a-input-search` when the built-in search icon button would disturb mobile layout.
- Product page search/create actions use a separate `product-toolbar` row below `page-title`; keep this pattern when adding more product filters or actions.

## Database conventions

- EF migrations may exist for explicit schema changes, but startup still relies on `DbBootstrapper` for `EnsureCreated` databases.
- `FlowerShop.Infrastructure/Persistence/DbBootstrapper.cs` is the current place for schema creation/patching.
- `FlowerShop.Infrastructure/Persistence/AppDbContext.cs` defines indexes, relationships, cascade delete rules, and decimal precision.
- If schema changes are introduced, docs must state whether they are implemented by EF model config, bootstrap SQL, EF migrations, or a combination.
- Image thumbnail columns are implemented by EF model/entity changes, `20260622090000_AddImageThumbnailUrls`, and `DbBootstrapper` PostgreSQL `ADD COLUMN IF NOT EXISTS` compatibility SQL so existing `EnsureCreated` deployments are patched safely.
- Push-subscription persistence currently uses EF model config plus `DbBootstrapper` compatibility SQL rather than a dedicated migration.
- Queries that include multiple collection navigations should use `AsSplitQuery()` to avoid EF Core multi-collection single-query warnings and cartesian result growth.

## Documentation conventions

- Keep `AGENTS.md` short and put details in `docs/`.
- Update the relevant docs whenever source code reveals or changes business rules, architecture, ownership, integrations, naming, or build/test behavior.
- Prefer concrete file paths and exact constants/status values over vague descriptions.

Greeting-card-specific conventions:

- Protect admin routes with both `auth` and `greeting-cards` route middleware; protect admin API with `PermissionAuthorize("greeting-cards")`.
- Keep `/card/{token}` and its public read API anonymous, without the default admin layout.
- Use random public tokens, return a presentation-only DTO, redact the token from API request-path logs, and disable proxy access logs only for exact token-bearing card routes.
- Schema changes must remain additive and idempotent for existing EnsureCreated deployments; do not execute schema changes against production as part of local checks.
- Public greeting text remains plain text; do not render it with `v-html`. Optional audio URLs must use HTTPS.
