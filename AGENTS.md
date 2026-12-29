# Project Memory

## Project overview

Flower Shop Management System la he thong admin noi bo cho shop hoa. Ung dung quan ly san pham, don hang, khach hang, thu chi, dashboard va tai khoan nhan vien.

## Tech stack

- Backend: ASP.NET Core 8 Web API, EF Core 8, PostgreSQL, JWT Bearer, Swagger.
- Frontend: Nuxt 3 SPA, Vue 3, TypeScript strict, Pinia, Axios, Ant Design Vue.
- Runtime/deploy: Docker Compose voi 2 service `api` va `frontend`.

## Architecture summary

- Backend dung Clean Architecture voi 4 project: `FlowerShop.Domain`, `FlowerShop.Application`, `FlowerShop.Infrastructure`, `FlowerShop.Api`.
- Domain chua entities; Application chua DTOs/contracts/use-case abstractions; Infrastructure chua EF Core, migrations, JWT, import va Web Push; API chua HTTP controllers, authorization, middleware va composition root.
- Frontend nam trong `frontend`, chia theo `pages`, `layouts`, `stores`, `composables`, `middleware`, `assets/css`.
- Database PostgreSQL duoc bootstrap bang `Database.EnsureCreated()` trong `DbBootstrapper`; du lieu SQLite cu can duoc migrate rieng truoc khi chuyen production sang connection string moi.
- Upload file local luu o `wwwroot/uploads`, API tra ve URL dang `/uploads/...`.

## Important business modules

- Auth va user permissions.
- Product catalog va product images.
- Orders, order items, order images, order logs.
- Customers keyed by phone.
- Cash transactions va dashboard finance summary.

## Coding rules

- Khong sua business logic khi task chi yeu cau tai lieu.
- Backend giu dependency direction `Domain <- Application <- Infrastructure`; API chi goi Application services, Application services chi goi repository interfaces, va DbContext chi duoc dung trong Infrastructure.
- Frontend giu pattern Composition API trong page, `useApi()` cho Axios, Pinia auth store, Ant Design Vue components.
- Permission key hien tai: `dashboard`, `dashboard-finance`, `products`, `orders`, `orders-delete`, `cash-transactions`, `customers`, `attendance`, `attendance-edit`, `attendance-delete`, `users`, `users-delete`, `greeting-cards`.
- Khi them endpoint can xem auth/permission behavior hien co truoc.

## Documentation rules

- Luon doc `AGENTS.md` truoc khi lam viec.
- Truoc khi quet repo, doc docs duoi `docs/` va dung chung de dinh vi file lien quan.
- Luon cap nhat docs khi phat hien kien thuc moi.
- Documentation la mot phan cua deliverable.
- Khong ket thuc task neu tai lieu khong dong bo voi source code.
- Feature lon hoac refactor dang ke phai dung ExecPlan theo `.agent/PLANS.md` neu file do ton tai.

## Documents to read

- `docs/architecture.md`
- `docs/project-structure.md`
- `docs/coding-conventions.md`
- `docs/business-rules.md`
- `docs/service-ownership.md`
- `docs/order-flow.md`
- `docs/product-flow.md`
- `docs/customer-flow.md`
- `docs/payment-flow.md`
- `docs/attendance-flow.md`
- `docs/greeting-card-flow.md`
- `docs/greeting-card-spec.md`
- `docs/order-delivery-type-flow.md`

## Workflow for future sessions

1. Read `AGENTS.md`.
2. Read relevant docs under `docs/`.
3. Locate files from docs before broad repo scans.
4. Make scoped source changes only when requested.
5. Update docs for any new business, architecture, ownership, integration, or naming knowledge.
6. Run relevant build/test checks when code changes are made.
