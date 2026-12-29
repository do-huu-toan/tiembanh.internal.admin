# Luồng thiệp lời chúc điện tử

## Tạo thiệp

1. Nhân viên có permission `greeting-cards` tạo thiệp nháp từ trang `/greeting-cards/new`.
2. Nhập tên người gửi/nhận, lời chúc plain text, theme, thời hạn tùy chọn, URL nhạc HTTPS tùy chọn, ảnh tùy chọn (tối đa 10 MB) và `OrderId` nếu muốn liên kết đơn.
3. Nhân viên lưu nháp hoặc chọn lưu/kích hoạt. Backend validate các trường, tạo token cryptographic khi activate và giữ thiệp trong bảng `GreetingCards`.
4. Admin tải QR PNG hoặc sao chép link `/card/{token}`. QR được sinh trên trình duyệt; server không lưu QR ảnh. Ảnh thiệp được xử lý thành WebP và lưu vào `/uploads/greeting-cards/`.

## Người nhận

1. Người nhận mở `/card/{token}` bằng QR; frontend route public không áp dụng middleware đăng nhập.
2. Public API chỉ trả lời thiệp `Active`, chưa hết hạn, qua DTO giới hạn nội dung hiển thị.
3. Trang hiện phong bì tương tác; chạm hoặc nhấn Enter/Space sẽ lật nắp, trượt lá thư ra rồi hiện lời chúc theo grapheme/typewriter. Có ảnh tùy chọn, hoa rơi nhẹ, skip/replay và tôn trọng reduced-motion.
4. Nhạc URL HTTPS chỉ phát sau tương tác; lỗi tải audio không chặn thiệp.
5. Mỗi lần public API tải thành công, hệ thống tăng `OpenCount` và cập nhật thời điểm mở đầu/cuối.

## Thu hồi và hết hạn

- Revoke đổi status thành `Revoked`, link hiện tại lập tức không trả nội dung.
- Kích hoạt lại thiệp đã revoke tạo token mới; QR/link cũ không được khôi phục.
- `ExpiresAtUtc` null nghĩa là không hết hạn; khi đã qua hạn, API public trả cùng trạng thái không khả dụng như token sai/đã revoke.
- Dữ liệu admin được giữ lại để tra cứu; MVP không hard-delete thiệp.

## Schema và rollout an toàn

- `GreetingCards` là bảng mới, FK tùy chọn tới `Orders` với `ON DELETE SET NULL`; `ImageUrl` và `ImageThumbnailUrl` là cột bổ sung idempotent; không cập nhật dữ liệu orders/customers hiện hữu.
- Bootstrap SQL dùng `CREATE TABLE/INDEX IF NOT EXISTS` để tương thích database đã có schema.
- Không chạy app, migration hoặc bootstrap với connection string production trong quá trình code/build tại máy dev.
- Public token bị che trong application request-path logs; gateway và frontend Nginx tắt access log riêng cho URL API/card khớp token 48 ký tự hex. Public API query string cũng được che khỏi application log; trang thiệp đặt no-referrer để hạn chế lộ token khi mở URL nhạc ngoài. Các route khác giữ logging hiện tại.
