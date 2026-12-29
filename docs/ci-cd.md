# CI/CD cho VPS

## Luồng chạy

Workflow `.github/workflows/ci-cd.yml` chạy trên GitHub Actions:

- Pull request vào `master`: restore, build, chạy xUnit backend; `npm ci` và `npm run generate` frontend; kiểm tra cú pháp Nginx gateway với chứng chỉ tạm. Không deploy.
- Job backend chạy PostgreSQL 16 service để kiểm tra giao dịch kho đồng thời khi `TEST_POSTGRES_CONNECTION` được cấp; local test không có biến này bỏ qua phần integration database.
- Push/merge vào `master`: chạy lại ba job kiểm tra, chỉ khi cả ba thành công mới deploy.
- `workflow_dispatch` trên `master`: chạy kiểm tra rồi deploy thủ công khi cần.

Job deploy chạy tuần tự để các lần push gần nhau không triển khai chồng nhau. Nó gửi đúng SHA vừa qua CI sang VPS, fetch và fast-forward checkout `master` tới SHA đó, chạy `docker compose --env-file .env up -d --build`, rồi kiểm tra ba container `api`, `frontend`, `gateway` đang chạy. Nếu build Docker thất bại, các container đang chạy vẫn giữ nguyên. Bước kiểm tra container không thay thế smoke test HTTP/API sau triển khai.

Workflow không chạy `nuxi typecheck` vì source hiện còn lỗi type ở plugin PWA và trang đơn hàng; `npm run generate` vẫn phải thành công. Khi sửa hết lỗi type, thêm typecheck vào job frontend.

## Cấu hình GitHub

Vào repository **Settings → Secrets and variables → Actions** rồi tạo repository secrets:

| Tên | Giá trị |
| --- | --- |
| `VPS_HOST` | IP hoặc DNS công khai mà GitHub runner có thể SSH tới. `vps-dht` trong dấu nhắc shell chỉ là hostname của máy, chưa chắc truy cập được từ Internet. |
| `VPS_USER` | Tài khoản SSH, hiện tại là `root` theo đường dẫn VPS đã cung cấp. |
| `VPS_SSH_KEY` | Private key của tài khoản SSH dùng riêng cho deploy; public key tương ứng nằm trong `authorized_keys` trên VPS. |
| `VPS_APP_DIR` | `/root/workspace/tiemhoahihi.internal.admin` theo đường dẫn hiện tại. |

Tùy chọn: tạo Actions variable `VPS_SSH_PORT` nếu SSH không dùng cổng `22`. Có thể tạo secret `VPS_KNOWN_HOSTS` chứa dòng host key đã đối chiếu fingerprint để xác thực máy chủ; nếu không có, workflow sẽ dùng `ssh-keyscan` lúc chạy. Không lưu private key hoặc mật khẩu database trong Git.

Trên VPS, checkout trong `VPS_APP_DIR` phải ở nhánh `master`, có quyền `git fetch` không cần nhập mật khẩu và không có thay đổi tracked chưa commit. Docker Engine và Docker Compose plugin phải hoạt động với `VPS_USER`. File `.env` ở thư mục này tiếp tục giữ các biến PostgreSQL, JWT, Web Push, URL và volume upload theo `.env.example`; pipeline không ghi đè nó. Trước khi triển khai domain mới, cập nhật các URL trong `.env` sang `https://tiemhoahihi.com` và cấp chứng chỉ cho `tiemhoahihi.com` cùng `www.tiemhoahihi.com` dưới `/etc/letsencrypt/live/tiemhoahihi.com/`. `FLOWERSHOP_UPLOADS_DIR` và PostgreSQL vẫn nằm ngoài container để giữ dữ liệu khi rebuild.

Trên VPS đang dùng Certbot webroot `/opt/certbot/www`, có thể cấp chứng chỉ trước khi merge bằng `certbot certonly --webroot -w /opt/certbot/www --cert-name tiemhoahihi.com -d tiemhoahihi.com -d www.tiemhoahihi.com`. Xác nhận cả `fullchain.pem` và `privkey.pem` tồn tại trong `/etc/letsencrypt/live/tiemhoahihi.com/`. Lệnh cấp chứng chỉ không yêu cầu thay đổi Nginx đang chạy vì route HTTP-01 đã có sẵn. Kiểm tra `.env` trước khi deploy để URL frontend, CORS và Web Push không còn trỏ tới domain cũ.

## Kiểm tra và xử lý sự cố

1. Tạo pull request để xác nhận ba job `Build and test API`, `Generate frontend` và `Validate gateway Nginx config` qua.
2. Sau khi merge vào `master`, xem job `Deploy to VPS` và kiểm tra trang public/API bằng trình duyệt hoặc HTTP request.
3. Nếu deploy báo checkout bẩn hoặc không ở `master`, kiểm tra trực tiếp VPS; workflow không tự `reset --hard` hay xóa file của server. Sau khi các thay đổi production trong `docker-compose.yml` và `gateway/nginx.conf` đã được đưa vào repo, chạy `git stash push -m "pre-deploy gateway config" -- docker-compose.yml gateway/nginx.conf` trên VPS để giữ bản gốc rồi chạy lại workflow. Không dùng `git stash -u`: file `.env` và dữ liệu local phải ở nguyên vị trí. Kiểm tra `git status --short` trước khi chạy lại; file untracked không chặn bước kiểm tra tracked của script.
4. Nếu deploy báo thiếu secret, bổ sung đúng tên ở GitHub Actions. Nếu SSH thất bại, kiểm tra IP/DNS, port, firewall, key và `authorized_keys`.
5. Nếu Docker build hoặc container lỗi, xem `docker compose --env-file .env ps` và `docker compose --env-file .env logs --tail=100 api frontend gateway` trên VPS.

Backend gọi `DbBootstrapper.InitializeAsync` khi khởi động và có thể sửa schema PostgreSQL. Sao lưu PostgreSQL và `docker-data/uploads` trước các lần phát hành có thay đổi schema. Pipeline này chưa tự động sao lưu hoặc rollback database.

Gateway dùng chứng chỉ từ `/etc/letsencrypt` trên VPS và phụ thuộc DNS nội bộ Docker cho `thi-thut-api`/`thi-thut-web` trên network `tiemhoahihiinternaladmin_default`. Sau khi Compose dựng lại gateway, kiểm tra `docker exec flower-shop-gateway getent hosts thi-thut-api thi-thut-web`, `docker compose --env-file .env logs --tail=100 gateway`, HTTPS qua domain public, và các đường dẫn `/co-thi-thut/`, `/co-thi-thut/api/` và `/co-thi-thut/hubs/`.
