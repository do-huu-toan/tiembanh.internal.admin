# Flower Shop Management System

He thong quan ly noi bo cho shop hoa, gom:

- Backend: ASP.NET Core 8 Web API + EF Core + PostgreSQL (Clean Architecture: Domain, Application, Infrastructure, Api)
- Frontend: Nuxt 3 + TypeScript + Pinia + Axios + Ant Design Vue

## Cau truc

- `backend/FlowerShop.Api`: API backend (controllers, auth, middleware)
- `backend/FlowerShop.Application`: DTO, service nghiep vu, repository interface
- `backend/FlowerShop.Domain`: entity
- `backend/FlowerShop.Infrastructure`: EF Core PostgreSQL, repository, JWT, import Excel, Web Push, xu ly anh
- `frontend`: giao dien admin
- `gateway`: Nginx gateway public (HTTPS, route `/api`, `/uploads`, `/hangfire`)
- `docs`: tai lieu kien truc va nghiep vu

## Chuc nang da co

- JWT login va endpoint `auth/me`
- CRUD san pham + upload anh local
- CRUD don hang
- Tao don nhanh voi san pham co san hoac nhap ten san pham tay
- Cap nhat trang thai don
- Upload nhieu anh don hang
- Log lich su thay doi don hang
- CRUD thu chi
- Dashboard tong hop, revenue chart va xuat bao cao Excel
- Import don hang tu Excel
- Form dat hoa public cho khach (`/dat-hoa`)
- Cham cong nhan vien
- Quan ly tai khoan va phan quyen theo man hinh
- Web Push thong bao don moi (PWA)
- Thiep chuc mung dien tu co QR (`/card/{token}`)

## Tai khoan mac dinh

- Username: `admin`
- Password: `admin123`

## Chay backend

```powershell
dotnet run --project backend/FlowerShop.Api/FlowerShop.Api.csproj --launch-profile http
```

Backend mac dinh:

- API: `http://localhost:5081`
- Swagger: `http://localhost:5081/swagger`

Database PostgreSQL lay tu `ConnectionStrings:DefaultConnection` trong `backend/FlowerShop.Api/appsettings.json` (co the override bang bien moi truong `ConnectionStrings__DefaultConnection`). Khi khoi dong, `DbBootstrapper` chay `EnsureCreated`, tao index va seed du lieu mac dinh.

## Chay frontend

```powershell
cd frontend
npm install
npm run dev
```

Frontend mac dinh:

- `http://localhost:3000`

Neu can doi API base:

```powershell
$env:NUXT_PUBLIC_API_BASE="http://localhost:5081/api"
$env:NUXT_PUBLIC_ASSET_BASE="http://localhost:5081"
npm run dev
```

## Chay Docker production

Copy file cau hinh mau va sua gia tri production:

```powershell
Copy-Item .env.example .env
```

Can doi toi thieu:

- `JWT_KEY`: secret dai, ngau nhien, khong dung gia tri mau.
- `FRONTEND_PUBLIC_URL`: URL public cua frontend admin.
- `NUXT_PUBLIC_API_BASE`: URL public API, vi du `https://api.example.com/api`.
- `NUXT_PUBLIC_ASSET_BASE`: URL public backend de load anh upload.
- `GATEWAY_PORT`, `GATEWAY_HTTPS_PORT`: port public expose ra ngoai, mac dinh `80` va `443`.
- `FRONTEND_BUILD_NODE_OPTIONS`: Node heap cho buoc build frontend, mac dinh `--max-old-space-size=2048`.
- `POSTGRES_HOST`, `POSTGRES_PORT`, `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`: ket noi PostgreSQL cai truc tiep tren host (khong nam trong Docker Compose).
- `WEB_PUSH_SUBJECT`, `WEB_PUSH_PUBLIC_KEY`, `WEB_PUSH_PRIVATE_KEY`: cap khoa VAPID cho Web Push.
- `HANGFIRE_DASHBOARD_USERNAME`, `HANGFIRE_DASHBOARD_PASSWORD`: basic auth cho `/hangfire`.
- `FLOWERSHOP_UPLOADS_DIR`: thu muc host luu anh upload.

Luu y: frontend Docker build dung `npm run generate` va serve bang Nginx, nen `NUXT_PUBLIC_API_BASE` va `NUXT_PUBLIC_ASSET_BASE` duoc gan luc build image. Neu doi hai gia tri nay, can build lai frontend image.

Chay:

```powershell
docker compose up --build -d
```

Du lieu production duoc mount ra ngoai container:

- Anh upload: `${FLOWERSHOP_UPLOADS_DIR}`

Database PostgreSQL nam ngoai Docker Compose; can backup PostgreSQL cung voi thu muc upload.

Docker Compose production chi publish gateway Nginx ra host qua `${GATEWAY_PORT:-80}` va `${GATEWAY_HTTPS_PORT:-443}` (chung chi Let's Encrypt mount tu `/opt/certbot`). API va frontend chi expose trong Docker network; gateway redirect HTTP sang HTTPS, route `/api`, `/uploads` va `/hangfire` ve backend, cac route con lai ve frontend.

## Ghi chu

- File upload luu trong `backend/FlowerShop.Api/wwwroot/uploads`
- Backend hien dang dung `Database.EnsureCreated()` (khong chay EF migrations); cac migration SQLite cu chi con la lich su
- Frontend Docker production la static Nuxt SPA duoc serve bang Nginx
- Chi tiet kien truc va nghiep vu xem trong `docs/`
