# Flower Shop Management System

He thong quan ly noi bo cho shop hoa/tiem banh, gom:

- Backend: ASP.NET Core 8 Web API + EF Core + PostgreSQL (Clean Architecture: Domain, Application, Infrastructure, Api)
- Frontend: Nuxt 3 + TypeScript + Pinia + Axios + Ant Design Vue

## Cau truc

- `backend/FlowerShop.Api`: API backend (controllers, auth, middleware)
- `backend/FlowerShop.Application`: DTO, service nghiep vu, repository interface
- `backend/FlowerShop.Domain`: entity
- `backend/FlowerShop.Infrastructure`: EF Core PostgreSQL, repository, JWT, import Excel, Web Push, xu ly anh
- `frontend`: giao dien admin
- `gateway`: Nginx gateway cu, khong con duoc Compose Coolify su dung
- `docs`: tai lieu kien truc va nghiep vu

## Chay local

Backend:

```powershell
dotnet run --project backend/FlowerShop.Api/FlowerShop.Api.csproj --launch-profile http
```

Backend mac dinh: `http://localhost:5081`.

Frontend:

```powershell
cd frontend
npm install
npm run dev
```

Frontend dev mac dinh: `http://localhost:3000`.

## Deploy production bang Coolify

Compose production gom hai service:

- `frontend`: Nginx phuc vu Nuxt SPA tren cong noi bo `3100`; day la service duy nhat can gan domain trong Coolify.
- `api`: ASP.NET Core tren cong noi bo `5181`; khong gan domain public rieng.
- Nginx trong frontend proxy `/api`, `/uploads`, va `/hangfire` toi `api:5181`. Trinh duyet chi dung mot origin, khong can expose API port ra host.
- PostgreSQL van cai truc tiep tren VPS; API ket noi qua `host.docker.internal:5432`.
- Uploads duoc bind-mount tu host qua `FLOWERSHOP_UPLOADS_DIR`; giu nguyen duong dan nay khi redeploy de khong mat anh.

### Cau hinh Coolify

1. Tao Compose resource tu repository va chon file `docker-compose.yml`.
2. Gan domain HTTPS vao service `frontend`, target port `3100`. Khong gan domain vao `api`.
3. Khai bao cac bien moi truong trong Coolify theo `.env.example`, dac biet `POSTGRES_*`, `JWT_KEY`, `WEB_PUSH_*`, va `HANGFIRE_DASHBOARD_*`.
4. Dat `FRONTEND_PUBLIC_URL` va `WEB_PUSH_SUBJECT` bang origin HTTPS that cua ban. Dat `POSTGRES_HOST=host.docker.internal`, `POSTGRES_DB=tiembanh`, `POSTGRES_USER=tiembanh`.
5. Dat `FLOWERSHOP_UPLOADS_DIR` thanh thu muc tuyet doi tren VPS, vi du `/opt/tiembanh/uploads`; tao thu muc va dam bao user Docker co quyen ghi.
6. Deploy. Kiem tra trang chu, dang nhap/API, tai anh tu `/uploads`, va Hangfire neu can.

Luu y: `3100` va `5181` la cong noi bo trong Docker network, khong publish `ports` ra VPS. Chinh viec nay tranh xung dot voi cac ung dung khac tren host. Coolify/Traefik public HTTPS vao frontend.

### Bien moi truong

Copy `.env.example` lam danh sach bien can khai bao. Khong commit file `.env` that. Cac gia tri secret phai duoc thay bang secret rieng truoc khi deploy.

### Du lieu can backup

- PostgreSQL database.
- Thu muc uploads tren host (`FLOWERSHOP_UPLOADS_DIR`).

Backend goi `DbBootstrapper.InitializeAsync` khi khoi dong va co the tao/cap nhat schema; backup database truoc cac lan deploy co thay doi schema.

## Ghi chu

- File upload duoc phuc vu tu `/uploads/...`.
- Backend hien dang dung `Database.EnsureCreated()` (khong chay EF migrations); cac migration SQLite cu chi con la lich su.
- Frontend Docker production la static Nuxt SPA duoc serve bang Nginx.
- Chi tiet kien truc va nghiep vu xem trong `docs/`.
