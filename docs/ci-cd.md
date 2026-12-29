# Deploy tren VPS bang Coolify

## Kien truc deploy

Compose production gom hai service:

- `frontend`: Nginx serve Nuxt SPA tren cong noi bo `3100`. Gan domain HTTPS vao service nay trong Coolify.
- `api`: ASP.NET Core tren cong noi bo `5181`. Khong gan domain public rieng.
- Nginx cua frontend proxy `/api`, `/uploads`, va `/hangfire` toi `api:5181`, nen browser chi su dung mot origin.
- PostgreSQL cai truc tiep tren VPS, API ket noi qua `host.docker.internal:5432`.
- Uploads bind-mount tu host vao `/app/wwwroot/uploads`.

## Tao Compose resource

1. Trong Coolify, tao resource loai Docker Compose tu repository nay.
2. Chon branch can deploy va Compose file `docker-compose.yml`.
3. Gan domain HTTPS vao service `frontend`, target port `3100`.
4. Khong expose hoac gan domain rieng cho service `api`.
5. Khai bao cac bien moi truong can thiet theo `.env.example` trong Coolify.

## Bien moi truong bat buoc

- PostgreSQL: `POSTGRES_HOST=host.docker.internal`, `POSTGRES_PORT=5432`, `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`.
- JWT: `JWT_KEY` la secret ngau nhien dai, khong dung gia tri mau.
- Web Push: `WEB_PUSH_SUBJECT`, `WEB_PUSH_PUBLIC_KEY`, `WEB_PUSH_PRIVATE_KEY`; frontend build va backend runtime phai dung cung mot public key.
- Hangfire: `HANGFIRE_DASHBOARD_USERNAME`, `HANGFIRE_DASHBOARD_PASSWORD`.
- CORS/site: `FRONTEND_PUBLIC_URL` phai la origin HTTPS that; `WEB_PUSH_SUBJECT` cung phai la URL HTTPS that.
- Uploads: `FLOWERSHOP_UPLOADS_DIR` nen la duong dan tuyet doi tren VPS, vi du `/opt/tiembanh/uploads`. Tao thu muc truoc va dam bao Docker co quyen ghi.
- Frontend: `NUXT_PUBLIC_API_BASE=/api`, `NUXT_PUBLIC_ASSET_BASE=` de su dung same-origin. Cac gia tri nay duoc nhung vao static bundle luc build, nen thay doi can rebuild frontend.

Khong commit file `.env` that vao Git. Dat secrets trong Coolify environment variables.

## Kiem tra sau deploy

1. Trang chu va cac route SPA (vi du `/orders`) load duoc sau refresh.
2. Dang nhap va cac request `/api/...` tra ve response tu API.
3. Anh san pham/don hang duoc tai tu `/uploads/...`.
4. `/hangfire` chi truy cap duoc voi basic authentication.
5. Kiem tra logs cua ca hai service neu co loi ket noi database hoac proxy.

## Backup va rollback

- Backup PostgreSQL va thu muc uploads tren host truoc khi deploy co thay doi schema.
- Backend goi `DbBootstrapper.InitializeAsync` khi khoi dong va co the tao/cap nhat schema.
- Khi rollback image/source, khong rollback database bang cach xoa volume hay thu muc uploads.
- Compose chi expose cong noi bo `3100` va `5181`; khong them `ports:` neu khong co nhu cau publish truc tiep ra host.

## Luu y bao mat

Khong dua password database, JWT signing key, VAPID private key, hoac Hangfire password vao source code. Neu secrets da tung duoc commit len repository, hay rotate secrets do va cap nhat gia tri moi trong Coolify.
