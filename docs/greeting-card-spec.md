# Thiệp lời chúc điện tử bằng QR — Spec

## 1. Mục tiêu

Thay thiệp giấy bằng thiệp điện tử riêng cho từng đơn hoa. Nhân viên nhập lời chúc khách cung cấp, chọn giao diện và nhạc tùy chọn, sau đó tạo QR/link để người nhận mở thiệp trên điện thoại. Đây là trải nghiệm mở một tấm thiệp cá nhân, không phải màn hình chạy lời chúc chung hoặc slideshow luân phiên.

## 2. Căn cứ và giả định

- Frontend hiện là Nuxt 3 SPA; admin dùng Ant Design Vue, `useApi()`, `useAuthStore()` và `useAuthorize()`.
- Route đặt hoa public hiện có tại `frontend/pages/dat-hoa.vue`; tham khảo cách tổ chức trang public nhưng không dùng luồng tạo đơn anonymous hiện hữu.
- Backend áp dụng Clean Architecture: entity ở Domain; DTO/service/repository ở Application; EF Core ở Infrastructure; controller và authorization ở API.
- Stitch có design system **Botanical Keepsake**: nền kem, hồng đất, xanh lá, serif thanh lịch và cảm giác giấy/thiệp thủ công. Project **“Cờ Thì Thụt UI”** không thuộc phạm vi và không dùng làm tham chiếu.
- MVP giả định thiệp có thể gắn với đơn hàng hoặc đứng riêng; nhạc tùy chọn được nhập bằng URL HTTPS; file nhạc do shop/khách tự lưu trữ, hệ thống không upload hoặc proxy file trong MVP.
- Public token là mã ngẫu nhiên khó đoán, không phải ID database. Link được xem như quyền truy cập thiệp.

## 3. Ngoài phạm vi

- Khách hàng tự tạo/chỉnh sửa thiệp trên website.
- Gửi SMS/email, thanh toán phí thiệp, phân tích lượt xem nâng cao.
- Trình phát nhiều lời chúc hoặc ticker chạy liên tục.
- Cho phép nhúng HTML/script trong lời chúc.

## 4. Vai trò và quyền

### Nhân viên được cấp quyền
- Xem danh sách thiệp.
- Tạo và sửa thiệp khi còn ở trạng thái nháp/hoạt động.
- Xem trước trang public.
- Tạo/tải QR và sao chép link.
- Vô hiệu hóa/kích hoạt lại thiệp; lưu trữ thay vì hard-delete trong MVP.

### Người nhận
- Truy cập public bằng token trong QR/link; không cần đăng nhập.
- Chỉ nhận dữ liệu trình bày thiệp; không đọc được đơn hàng, thông tin liên hệ hay danh sách thiệp khác.

### Quyền đề xuất
- Thêm permission key màn hình `greeting-cards` vào danh sách quyền frontend/backend.
- Admin có quyền mặc định như module hiện tại; nhân viên cần permission tương ứng.
- Navigation và API quản trị cùng áp dụng quyền. API public chỉ mở đúng thao tác đọc theo token.

## 5. Luồng nghiệp vụ

1. Nhân viên mở **Thiệp điện tử** và chọn **Tạo thiệp mới**.
2. Nhập người gửi, người nhận, lời chúc; có thể liên kết đơn hàng.
3. Chọn theme và nhạc tùy chọn, xem trước ở kích thước điện thoại.
4. Lưu nháp hoặc kích hoạt. Khi kích hoạt, tạo token public nếu chưa có.
5. Tạo QR từ URL public; nhân viên tải/in QR gửi cùng bó hoa.
6. Người nhận quét QR, mở phong bì/thiệp; lời chúc được viết ra từng ký tự. Có thể bỏ qua hoặc phát lại animation.
7. Nhạc chỉ bắt đầu sau tương tác của người nhận; có nút tắt/bật.
8. Admin có thể thu hồi thiệp; link thu hồi không còn tiết lộ nội dung và hiển thị thông báo thân thiện.

## 6. Dữ liệu đề xuất

Entity `GreetingCard` thuộc Domain:

- `Id`: khóa nội bộ, không xuất hiện trong URL public.
- `PublicToken`: nullable ở bản nháp; khi kích hoạt tạo token ngẫu nhiên unique, tối thiểu 128 bit entropy; unique index cho phép nhiều giá trị null.
- `OrderId`: nullable; liên kết đơn hàng nếu có. Khi đơn hàng bị xóa, ưu tiên giữ thiệp và đặt liên kết về null.
- `SenderName`, `RecipientName`: tên hiển thị.
- `Message`: plain text, giới hạn độ dài để dễ trình bày.
- `ThemeKey`: theme trong danh sách cho phép.
- `MusicUrl`: nullable, URL HTTPS tối đa 1.000 ký tự do nhân viên nhập.
- `ImageUrl`, `ImageThumbnailUrl`: nullable; ảnh do nhân viên tải lên (tối đa 10 MB), server xử lý và lưu trong `/uploads/greeting-cards/`.
- `Status`: `Draft`, `Active`, `Revoked`.
- `ExpiresAtUtc`: nullable; null là không tự hết hạn.
- `OpenCount`, `FirstOpenedAtUtc`, `LastOpenedAtUtc`: thống kê tối thiểu.
- `CreatedAtUtc`, `UpdatedAtUtc`, thông tin người tạo/cập nhật nếu phù hợp convention.

`Expired` là trạng thái hiệu lực suy ra khi thiệp Active và `ExpiresAtUtc <= now`; không cần job đổi trạng thái. Token bị thu hồi không tái sử dụng. Nếu cần đổi link, phát token mới và vô hiệu link cũ.

Theme phải thuộc allowlist; `MusicUrl` chỉ được trả ra public card DTO sau khi admin lưu URL HTTPS hợp lệ.

## 7. API đề xuất

Tên route chốt theo controller conventions khi implement.

### API quản trị — xác thực và permission `greeting-cards`
- `GET /api/greeting-cards`: danh sách có paging, tìm kiếm theo người gửi/người nhận/nội dung và lọc trạng thái (thiệp hết hạn tách khỏi đang hoạt động).
- `GET /api/greeting-cards/{id}`: chi tiết cho form và preview.
- `POST /api/greeting-cards`: tạo nháp; validate `OrderId` nếu có.
- `PUT /api/greeting-cards/{id}`: sửa lời chúc, theme, nhạc, hạn hiệu lực.
- `POST /api/greeting-cards/{id}/image`: upload ảnh thiệp, tối đa 10 MB; server xác thực nội dung ảnh, chuyển WebP và lưu cùng thumbnail.
- `DELETE /api/greeting-cards/{id}/image`: xóa ảnh khỏi thiệp và dọn file tương ứng.
- `POST /api/greeting-cards/{id}/activate`: kích hoạt và đảm bảo có token.
- `POST /api/greeting-cards/{id}/revoke`: thu hồi public access.
- Revoke rồi kích hoạt lại sẽ phát token mới; không có thao tác rotate riêng trong MVP.

QR được sinh ở frontend từ URL public API trả về hoặc từ public base URL cấu hình; không cần endpoint ảnh QR ở backend.

### API public — anonymous, chỉ đọc
- `GET /api/public/greeting-cards/{token}`: trả DTO public khi token hợp lệ, thiệp Active và chưa hết hạn.
- Chỉ trả `senderName`, `recipientName`, `message`, theme, metadata bài nhạc và `imageUrl` tùy chọn.
- Không trả `Id`, `OrderId`, thông tin nhân viên, điện thoại/email, trạng thái nội bộ hoặc audit fields.
- Mỗi lần GET public hợp lệ tăng lượt mở (refresh/retry cũng được tính trong MVP).
- Token sai, thiệp Revoked hoặc hết hạn không được làm lộ nội dung; phản hồi không tiết lộ thiệp có tồn tại hay không.

## 8. Frontend và trải nghiệm

### Admin
- `/greeting-cards`: danh sách, tìm kiếm/lọc, paging, trạng thái và thao tác.
- `/greeting-cards/new`: tạo thiệp.
- `/greeting-cards/{id}`: xem/sửa, QR và link.
- Ảnh tùy chọn: upload/xóa qua API admin; form hiển thị preview trước khi lưu/kích hoạt.
- Route khai báo middleware `auth` và `greeting-cards`; middleware kiểm tra quyền admin hoặc permission `greeting-cards`.
- Thêm navigation item/icon/selected state trong `frontend/layouts/default.vue`.
- Form preview mobile; lỗi validate không làm mất nội dung đã nhập.

### Public
- `/card/{token}`: không gắn auth middleware, không dùng admin shell.
- Vì app static-generate, kiểm tra cấu hình route generation và Nginx fallback để deep link mở trực tiếp được.
- Ban đầu hiện phong bì. Người nhận chạm vào phong bì (hoặc Enter/Space khi focus) để nắp mở, lá thư trượt ra rồi bắt đầu reveal lời chúc.
- Sau thao tác mở, hiện tên người nhận, lời chúc và người gửi theo theme; có bỏ qua, phát lại và bật/tắt nhạc.
- Dùng font Allura tự lưu trong frontend để chữ viết tay mảnh, tự nhiên và có glyph tiếng Việt; reveal theo grapheme để không tách dấu tổ hợp. Có ảnh tùy chọn được đóng khung trên thiệp.
- Tạo hoa rơi nhẹ ở trang public, tôn trọng `prefers-reduced-motion` (tắt hoa rơi và rút gọn animation); animation không phải điều kiện để đọc nội dung.
- Nhạc chỉ phát sau thao tác người dùng; lỗi tải nhạc không làm hỏng thiệp.
- Tối ưu mobile, keyboard/focus và tương phản.

### QR
- QR encode URL HTTPS public hoàn chỉnh, không nhúng lời chúc hoặc thông tin cá nhân.
- Tải PNG 420px có quiet zone, mức sửa lỗi H và tương phản để quét được.
- Xác minh QR trên domain triển khai, không trỏ localhost/dev.

## 9. Backend/schema và lưu trữ

- Thêm entity/DbSet/cấu hình quan hệ-index và repository ở Infrastructure; controller không dùng trực tiếp `AppDbContext`.
- Thêm DTO/interface/service ở Application; validate nghiệp vụ tại Application.
- Có controller admin và public riêng hoặc route groups rõ authorization; action public khai báo `[AllowAnonymous]` rõ ràng khi cần.
- Database hiện bootstrap bằng `EnsureCreatedAsync()`. Schema mới phải hoạt động với DB đã tồn tại: dùng EF migration hoặc SQL idempotent trong bootstrap theo convention dự án; cập nhật model snapshot nếu dùng migration.
- MVP không upload/proxy nhạc; admin cung cấp URL HTTPS tới file audio mà shop có quyền sử dụng.
- Nếu bổ sung upload ảnh/nhạc: giới hạn MIME/kích thước, xác minh nội dung, tên file ngẫu nhiên, validate storage path và quy định xóa file.

## 10. Bảo mật, riêng tư và vận hành

- Public token là bearer secret: sinh bằng cryptographic RNG, không tuần tự, không log đầy đủ; thu hồi được và được thay token mới khi kích hoạt lại thiệp đã revoke. App middleware và Nginx redacts/disable access log đúng các URL thiệp.
- Lời chúc plain text, encode khi render, không dùng `v-html`.
- Validate kích thước input, cân nhắc rate limit endpoint public, tránh cache lâu nội dung theo token.
- Public DTO không chứa thông tin đơn hàng/khách hàng ngoài tên do thiệp cung cấp.
- Public page đặt `noindex`; không thu thập IP/định danh người nhận nếu chưa có chính sách rõ.


## 11. Tiêu chí nghiệm thu

1. Người có quyền xem danh sách; người không quyền bị chặn ở UI và API.
2. Nhân viên tạo nháp, liên kết đơn hàng tùy chọn, chỉnh sửa và kích hoạt thiệp.
3. Kích hoạt tạo token khó đoán; QR encode đúng URL.
4. Quét QR trên điện thoại mở đúng thiệp không cần đăng nhập.
5. Tiếng Việt hiển thị đúng; animation viết từng ký tự/grapheme, có thể bỏ qua và phát lại.
6. Nhạc không tự phát trước tương tác; tắt/bật được; lỗi nhạc không ảnh hưởng thiệp.
7. Public API không trả dữ liệu admin/đơn hàng; token sai, thiệp revoked/hết hạn không hiển thị nội dung.
8. Revoke và kích hoạt lại làm link/token cũ mất quyền truy cập.
9. Public deep link hoạt động sau static deploy/Nginx và khi reload trực tiếp.
10. Public page dùng được trên mobile, hỗ trợ reduced-motion, có trạng thái tải/lỗi/hết hạn.

## 12. Kế hoạch kiểm thử

- Application/service: create/update/activate/revoke, validate đơn hàng/theme/track, expiry, token uniqueness.
- Repository/schema: unique index, paging/filtering, cập nhật open stats.
- API: admin permission, public anonymous, DTO không lộ trường nội bộ, xử lý token sai/hết hạn/revoked.
- Frontend: validate form, chọn/xem trước/tải/xóa ảnh, QR/link, animation phong bì, skip/replay, font Unicode tiếng Việt, audio opt-in, hoa rơi/reduced motion, mobile.
- Smoke deploy: quét QR/mở URL trên host production-like sau khi reload deep link.
- Chạy build/test phù hợp; bổ sung test project nếu repository chưa có test phù hợp module.

## 13. Tài liệu cần đồng bộ khi implement

- `docs/architecture.md`: module thiệp, public route/API và token model.
- `docs/project-structure.md`: entity/service/repository/controller/pages mới.
- `docs/coding-conventions.md`: permission `greeting-cards`, public route và schema strategy.
- `docs/service-ownership.md`: ownership module và files.
- Tạo `docs/greeting-card-flow.md`: vòng đời thiệp, QR, revoke/expiry và trải nghiệm người nhận.

## 14. Giả định cần xác nhận

- Theme ban đầu là một số theme cố định theo Botanical Keepsake; custom màu/font sâu chưa thuộc MVP.
- Nhạc là URL HTTPS tùy chọn do nhân viên nhập; cần xác nhận nguồn lưu trữ và quyền sử dụng của file.
- Liên kết đơn hàng tùy chọn; xóa đơn không xóa thiệp.
- Thiệp không hết hạn mặc định; nhân viên có thể đặt hạn.
- Revoke giữ dữ liệu để tra cứu; chưa hard-delete trong MVP.
- Một permission `greeting-cards` cho toàn bộ thao tác admin; chưa tách quyền xem và chỉnh sửa.

