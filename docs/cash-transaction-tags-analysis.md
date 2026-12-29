# Phân tích tag và báo cáo thu chi theo tháng

Trạng thái: đã triển khai trong source, chưa chạy bootstrap trên PostgreSQL local/test. Đã xác nhận: mỗi giao dịch có tối đa một tag; biểu đồ mặc định phân tích Chi và có thể chuyển sang Thu.

## Hiện trạng trước triển khai

- `CashTransaction` lưu `Type`, `Category` dạng text tự do, `Amount`, `Description`, `TransactionDate`, `CreatedAt`; chưa có bảng tag hay màu.
- `GET /api/cash-transactions` và `/paged` đã nhận `fromDate`, `toDate`, `type`. Repository lọc theo khoảng ngày và sắp xếp `TransactionDate` giảm dần, nhưng `frontend/pages/cash-transactions.vue` hiện chỉ gửi page/pageSize, chưa có bộ lọc.
- Trang thu chi có form Thu/Chi, Danh mục, Số tiền, Nội dung, Ngày giao dịch; ngày trong form được hiểu theo `Asia/Ho_Chi_Minh` rồi gửi ISO UTC.
- Dashboard cộng thu/chi từ các giao dịch thủ công, độc lập với doanh thu đơn hàng. Báo cáo Excel tháng đang xuất cột `Category`.
- Backend hiện chỉ trim `Category`/`Description`, chưa validate `Type`, `Amount` hoặc `Category`; frontend kiểm tra danh mục và số tiền dương.
- `DbBootstrapper` dùng `EnsureCreatedAsync()` và SQL idempotent để bổ sung schema trên PostgreSQL đang tồn tại. Các migration snapshot cũ vẫn chứa metadata SQLite, nên không nên coi chúng là trạng thái schema production.

## Giải pháp đã triển khai

`Category` là danh mục text bắt buộc của giao dịch; `Tag` là nhãn nhóm độc lập và không bắt buộc. Mỗi giao dịch có tối đa một tag để tổng tiền và tỷ lệ theo tag không bị đếm lặp. Tag thuộc riêng loại Thu hoặc Chi để form chỉ gợi ý các nhãn phù hợp; biểu đồ tách theo `Type` để tỷ lệ có mẫu số rõ ràng. Form và danh sách hiển thị cả danh mục lẫn tag; tag xuất hiện cạnh danh mục dưới dạng Ant Design `a-tag` có màu.

### Dữ liệu

- Bảng `CashTransactionTags`: `Id`, `Type` (`INCOME|EXPENSE`), `Name` (trim, giới hạn 120 ký tự), `NameKey` (khóa tên chuẩn hóa, unique giữa tag hoạt động trong cùng `Type`), `Color` (`#RRGGBB`), `IsDeleted`, `CreatedAt`.
- `CashTransactions.TagId` nullable FK tới tag; index `(TagId, TransactionDate)` cho lọc tag + ngày. Khóa ngoại dùng `ON DELETE SET NULL`: xóa cứng tag tự đưa giao dịch đang tham chiếu về `TagId = NULL`, không xóa `CashTransaction` hay thay đổi `Category`. Cờ `IsDeleted` vẫn được đọc để tương thích dữ liệu xóa mềm từ phiên bản trước; unique tên chỉ áp dụng cho tag còn hoạt động. Giao dịch chưa gắn tag được tính vào nhóm **Chưa gắn tag** để tổng biểu đồ khớp dữ liệu.
- Khi bảng tag còn rỗng và chưa có marker `CashTransactionTagBootstrap`, tạo các tag Chi gợi ý `Lương`, `Tiền nhà`, `Điện nước`, `Nhập hoa`, `Khác` và tag Thu `Khác`, sau đó ghi marker. Không tự tạo lại tag mặc định đã sửa/xóa ở lần khởi động sau, kể cả khi đã xóa cứng toàn bộ tag. Không suy ra tag từ `Category` cũ và không tự gán tag cho giao dịch lịch sử. `TagId` đã được lưu từ lần chạy phiên bản trước được giữ nguyên vì không thể phân biệt với tag người dùng gắn thủ công. Không sửa số tiền, loại, ngày, danh mục hoặc nội dung giao dịch.
- Client mới gửi `Category` riêng, `tagId` có thể null và `updateTag: true`; server xác thực tag được chọn tồn tại và cùng `Type`, nhưng không ghi đè `Category` bằng tên tag. Client PWA cũ chỉ gửi `Category` vẫn tạo giao dịch không tag; khi cập nhật, tag hiện có được giữ nếu `Type` không đổi. Có thể đổi tên/màu tag; đổi tên thay đổi nhãn hiển thị ở giao dịch cũ nhưng không đổi `Category`. Tag đã xóa mềm từ phiên bản trước không thể gắn mới, song giao dịch đang dùng tag đó vẫn giữ được khi chỉ sửa trường khác.

### API và quy tắc

- `GET /api/cash-transaction-tags?type=...`: danh sách tag hoạt động; `POST`: tạo tag gồm tên, loại và màu; `PUT /api/cash-transaction-tags/{id}`: sửa tên/màu; `PUT /api/cash-transaction-tags/{id}/color`: cập nhật màu; `DELETE /api/cash-transaction-tags/{id}`: xóa cứng tag và để database tự đặt `TagId = NULL` cho các giao dịch liên quan. Dùng `[Authorize]` và permission `cash-transactions` như module hiện có.
- Mở rộng `GET /api/cash-transactions/paged` và endpoint không phân trang với `tagIds` (nhiều ID, OR trong danh sách), `fromDate`, `toDate`, `type`; các nhóm điều kiện kết hợp AND. Bỏ trống hai ngày nghĩa là tìm toàn bộ lịch sử; một đầu ngày trống nghĩa là khoảng mở về phía đó. Khi thay bộ lọc, quay lại trang 1.
- `GET /api/cash-transactions/tag-summary?year=YYYY&month=MM&type=EXPENSE|INCOME`: tổng hợp trong một tháng, không phụ thuộc trang hiện tại. Trả `totalAmount`, `transactionCount` và mỗi nhóm `{ tagId, name, color, amount, count, percentage }`. Mặc định tháng hiện tại theo giờ Việt Nam và `EXPENSE`. Tính trên `TransactionDate` trong khoảng `[đầu tháng, đầu tháng sau)`; dùng `decimal`, nhóm trong database, không tải toàn bộ giao dịch lên frontend.
- `percentage = amount / totalAmount * 100` trong cùng một `Type` và tháng. Nếu tổng bằng 0, trả danh sách rỗng/tỷ lệ 0. Tag null vẫn có nhóm **Chưa gắn tag**. Biểu đồ này chỉ phản ánh giao dịch thu chi thủ công, không bao gồm doanh thu đơn hàng.
- Backend validate `Type` thuộc `INCOME|EXPENSE`, `Category` không rỗng, `Amount > 0`, tag nếu có phải tồn tại/cùng loại, tên tag không rỗng/không trùng, màu đúng định dạng. Trả thông báo tiếng Việt theo pattern API hiện có.

### Giao diện

- Trên `/cash-transactions`, thêm bộ lọc Loại, nhiều tag, Từ ngày, Đến ngày và nút xóa lọc. Ngày mặc định để trống, nên danh sách ban đầu hiển thị toàn bộ lịch sử theo phân trang. Bảng desktop và card mobile hiển thị danh mục và tag màu cạnh nhau.
- Trong modal giao dịch, giữ ô Danh mục nhập tự do và thêm ô chọn một tag tùy chọn theo loại Thu/Chi; đổi loại thì xóa tag không còn hợp lệ. Cho phép mở thao tác **Tạo tag** ngay tại đó. Khu vực quản lý tag có ô tìm kiếm theo tên cho tag hiện có trong loại Thu/Chi đang chọn, độc lập với ô nhập tên tag mới. Cho phép tạo, sửa tên/màu và xóa cứng tag sau xác nhận; giao dịch đang dùng tag chuyển sang **Chưa gắn tag**.
- Đặt khối **Phân tích theo tag** trên trang Thu chi: chọn tháng/năm riêng, chuyển Thu/Chi, tổng tiền và biểu đồ thanh ngang xếp theo số tiền giảm dần. Mỗi thanh hiển thị tên, màu, số tiền và phần trăm; giữ danh sách số liệu để đọc được trên mobile và bằng bàn phím. Bộ lọc ngày của danh sách không tự đổi phạm vi biểu đồ tháng; chọn một tag trên biểu đồ có thể áp dụng tag đó cho danh sách.
- Không thêm thư viện chart: biểu đồ thanh được dựng bằng HTML/CSS, đủ rõ số tiền/tỷ lệ và nhẹ cho Nuxt/PWA.

## Phạm vi source đã thay đổi

1. **Domain/Application:** thêm entity tag, `TagId` trên giao dịch, DTO cho tag/báo cáo, repository interfaces và service validation/tổng hợp. Mở rộng `ICashTransactionService` và đăng ký service mới trong `Application/DependencyInjection.cs`.
2. **Infrastructure:** cấu hình FK/index trong `AppDbContext`, repository lọc và `GROUP BY`, SQL tạo schema/seed tag idempotent trong `DbBootstrapper`, đăng ký repository. Giữ nguyên logic tổng hợp doanh thu đơn hàng của dashboard.
3. **API:** mở rộng `CashTransactionsController` cho filter/tag/summary, thêm controller quản lý tag theo permission `cash-transactions`; không đặt EF query ở controller.
4. **Frontend:** cập nhật `pages/cash-transactions.vue` cho filter, chọn/quản lý tag và biểu đồ tháng; bổ sung style responsive ở `assets/css/main.css` nếu cần.
5. **Tài liệu và kiểm tra:** cập nhật `payment-flow.md`, `business-rules.md`, `architecture.md`, `project-structure.md`, `service-ownership.md`; build backend/frontend và chạy unit tests. Chưa smoke test API/schema và giao diện với PostgreSQL local/test.

Khi triển khai, phát hành backend trước để client cũ vẫn dùng được, sau đó phát hành frontend chọn tag. `Category` tiếp tục là dữ liệu nghiệp vụ và cột của báo cáo Excel; không có kế hoạch loại bỏ trường này.

## Rủi ro và kiểm chứng khi triển khai

1. Xác minh kiểu cột `TransactionDate` thực tế và cách thời gian ISO UTC đang được lưu. Source hiện chuyển mốc ngày Việt Nam sang UTC ở bộ lọc, biểu đồ và dashboard cash totals; cần kiểm thử giao dịch sát 00:00 và ranh giới tháng trên PostgreSQL local/test. Không đổi dữ liệu thời gian cũ khi chưa xác định cách lưu.
2. Bootstrap trên database có sẵn phải tạo bảng/cột/index và seed lặp lại không tạo tag trùng hoặc gán tag vào Category cũ. Chỉ chạy schema check với PostgreSQL local/test, không dùng connection string production trên máy dev.
3. Xác minh client PWA cũ vẫn tạo/sửa giao dịch qua payload `Category`; báo cáo Excel tiếp tục hiển thị danh mục gốc.
4. Kiểm thử quyền trên API tag và summary, lọc nhiều tag + ngày mở + phân trang, tỷ lệ 0/100, tag chưa gắn, trùng tên khác hoa/thường, và cập nhật màu.

## Quyết định đã xác nhận

- Mỗi giao dịch có tối đa một tag; giao dịch chưa gắn tag thuộc nhóm riêng. Tổng tỷ lệ trong tháng là 100% trước khi làm tròn khi tổng tiền lớn hơn 0.
- Biểu đồ mở ở chế độ Chi, có thể chuyển sang Thu. Hai loại được tổng hợp riêng và không trộn trong cùng mẫu số.

## Xác minh source hiện tại

- `dotnet test FlowerShopManagement.sln --no-restore`: qua 18/18 bài test, gồm tỷ lệ tag theo tháng, từ chối tag khác loại, Category độc lập/tag tùy chọn, đổi tên/xóa cứng tag, metadata khóa ngoại `SetNull`, từ chối tên trùng, tương thích tag xóa mềm cũ, giữ/xóa tag khi cập nhật, và mốc ngày Việt Nam sang UTC.
- `dotnet build backend/FlowerShop.Api/FlowerShop.Api.csproj --no-restore -p:OutputPath=bin/CodexVerify/`: qua. Build solution vào output mặc định bị khóa DLL bởi IIS Express/Visual Studio đang chạy.
- `npm run build` và `npm run generate` trong `frontend`: qua; route `/cash-transactions` được prerender trong bản generate.
- `npx nuxi typecheck` còn lỗi ở plugin PWA và `pages/orders`, không báo lỗi ở `pages/cash-transactions.vue`.
- Chưa chạy API/bootstrap với PostgreSQL local/test trên máy này; cần smoke test schema/seed và giao dịch ở ranh giới tháng trước khi triển khai production.
