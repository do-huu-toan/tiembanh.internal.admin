# Kế hoạch quản lý tồn kho nguyên liệu

Trạng thái: MVP triển khai trên nhánh `feature/manager-stock` từ 2026-11-23. Tự động giữ/xuất kho mặc định tắt bằng `INVENTORY_ENABLED=false` cho tới khi nhập tồn đầu kỳ và định mức. Lô, hạn dùng, giá vốn và API đảo phiếu trực tiếp để dành giai đoạn sau.

## Mục tiêu và quyết định nghiệp vụ

Quản lý nguyên liệu như hoa theo cành, giấy gói theo tờ, ruy băng theo mét; theo dõi tồn thực tế, số đã giữ cho đơn và số còn có thể nhận đơn. Có phiếu nhập kho, phiếu điều chỉnh/kiểm kê, lịch sử biến động và cảnh báo tồn thấp. Giai đoạn đầu coi shop là một kho; chưa tách nhiều địa điểm.

- Đơn quản trị mới ở `CREATED` giữ (`on hold`) nguyên liệu ngay khi tạo. Đơn từ form khách ở `PENDING_APPROVAL` chưa giữ; duyệt sang `CREATED` mới giữ.
- Định mức trên sản phẩm tạo danh sách nguyên liệu gợi ý. Nhân viên được chỉnh lượng dự kiến theo từng đơn trước khi giữ kho và chỉnh lượng thực dùng trước khi hoàn thành.
- Khi đơn chuyển sang `COMPLETED`, trong cùng giao dịch cơ sở dữ liệu: sinh phiếu xuất kho, trừ tồn thực tế và giải phóng phần đang giữ. Không trừ kho ở thời điểm tạo/duyệt đơn.
- Nếu lượng cần giữ vượt số có thể dùng, chặn thao tác tạo/duyệt/sửa làm tăng lượng giữ và hiển thị nguyên liệu thiếu. Kiểm kê vẫn phải ghi nhận số lượng thực đếm được, kể cả khi số đó thấp hơn lượng đang giữ; trường hợp này hiển thị thiếu kho và chặn giữ thêm cho tới khi xử lý các đơn liên quan.
- Giai đoạn đầu chưa quản lý theo lô, hạn dùng hoặc tính giá vốn. Nhập kho và giao dịch thu chi là hai nghiệp vụ riêng; không tự tạo `CashTransaction` khi nhập nguyên liệu.

Các số hiển thị trên mỗi nguyên liệu:

```text
Tồn thực tế (OnHand) = tồn đầu kỳ + nhập + trả lại - xuất +/- điều chỉnh
Đang giữ (Reserved) = tổng nguyên liệu đang giữ cho các đơn chưa hoàn thành/hủy
Có thể dùng (Available) = OnHand - Reserved
```

Ví dụ tồn 100 cành, đơn đang giữ 20 cành: `OnHand = 100`, `Reserved = 20`, `Available = 80`. Hoàn thành đơn tạo phiếu xuất 20 cành: `OnHand = 80`, `Reserved = 0`, `Available = 80`; không trừ hai lần.

## Đối chiếu source hiện tại

- `Product` là mẫu sản phẩm bán hàng, chưa có công thức nguyên liệu. `OrderItem` có `ProductId` tùy chọn; nhân viên có thể nhập tên sản phẩm thủ công. Vì vậy không thể suy ra nguyên liệu chỉ từ mọi `OrderItem`.
- `OrderService.UpdateAsync` thay toàn bộ `OrderItem` khi sửa đơn. Kế hoạch nguyên liệu phải gắn với `OrderId` và lưu snapshot, không dựa vào `OrderItem.Id` cũ.
- Có cả đường tạo đơn quản trị, form công khai, import Excel, cập nhật toàn bộ đơn và cập nhật trạng thái riêng. Mọi đường chuyển đơn sang `CREATED`, `CANCELLED`, `COMPLETED` cần đi qua cùng quy tắc kho.
- Đơn hiện có thể bị xóa cứng. Lịch sử xuất kho phải được giữ lại với mã đơn snapshot khi đơn bị xóa.
- `DbBootstrapper` dùng `EnsureCreated` và SQL bổ sung cho database PostgreSQL đã tồn tại; thêm EF model đơn thuần sẽ không tạo bảng kho trên production hiện hữu.

## Mô hình dữ liệu đề xuất

| Bảng | Nội dung chính |
| --- | --- |
| `Materials` | Mã duy nhất, tên, nhóm, đơn vị gốc, ngưỡng cảnh báo, trạng thái hoạt động, thời gian tạo/sửa. Ngừng dùng thay vì xóa nguyên liệu có lịch sử. |
| `ProductMaterials` | `ProductId`, `MaterialId`, số lượng cho một sản phẩm. Đây là mẫu định mức; chỉnh mẫu không sửa các đơn đã giữ kho. |
| `OrderMaterials` | Snapshot lượng nguyên liệu theo `OrderId` và `MaterialId`, gồm số lượng và cờ `IsReserved`. Một đơn có thể có nhiều nguyên liệu; nguồn gợi ý chỉ dùng ở UI, không lưu thành cột. |
| `InventoryBalances` | Một dòng mỗi nguyên liệu: `OnHand`, `Reserved`, `UpdatedAt`. Cập nhật atomically trong cùng transaction với phiếu và trạng thái đơn. |
| `InventoryDocuments` | Phiếu `OPENING`, `RECEIPT`, `ORDER_ISSUE`, `RETURN`, `ADJUSTMENT`; thời điểm nghiệp vụ, người tạo, lý do, `OrderId` nullable, `OrderCodeSnapshot`, khóa chống ghi trùng. Phiếu đã ghi sổ không sửa/xóa; số thực tế sai được sửa bằng phiếu kiểm kê/điều chỉnh. |
| `InventoryDocumentLines` | Nguyên liệu, lượng tăng/giảm có dấu theo đơn vị gốc. Phiếu nhập có thể lưu lượng/đơn vị nhập và hệ số quy đổi sang đơn vị gốc, ví dụ `5 bó × 10 cành/bó = 50 cành`. Các dòng của một phiếu được ghi cùng transaction. |

Dùng `decimal` cho lượng nguyên liệu, không dùng `float`/`double`; quy định độ chính xác theo đơn vị (ví dụ cành/tờ là số nguyên, mét hoặc kg có phần thập phân). Mỗi nguyên liệu có một đơn vị gốc cố định sau khi phát sinh giao dịch. UI phải hiển thị phép quy đổi trước khi ghi phiếu nhập để người dùng kiểm tra. Ngày giờ lưu UTC, hiển thị theo giờ Việt Nam.

Chỉ số `InventoryBalances` là số liệu cập nhật nhanh; phiếu đã ghi sổ là lịch sử kiểm tra lại. `InventoryDocuments` dùng `SourceKey` duy nhất cho phiếu xuất theo đơn và `requestId` của phiếu nhập/kiểm kê/trả kho để gọi lại API không sinh hai phiếu. Với nhiều nguyên liệu, khóa các dòng số dư theo thứ tự `MaterialId` và cập nhật tất cả trong một PostgreSQL transaction để tránh vượt tồn khi hai nhân viên đặt đơn cùng lúc.

## Vòng đời đơn và kho

| Sự kiện | Tác động kho |
| --- | --- |
| Tạo `PENDING_APPROVAL` từ form khách | Không giữ, không xuất. |
| Tạo đơn quản trị ở `CREATED`, hoặc duyệt `PENDING_APPROVAL` sang `CREATED` | Tính định mức theo sản phẩm × số lượng, cho chỉnh theo đơn, kiểm tra `Available`, tăng `Reserved` atomically. |
| Chuyển `CREATED`/`PROCESSING`/`DELIVERED` | Giữ nguyên reservation; đổi trạng thái đơn không tự tạo phiếu xuất. |
| Sửa đơn chưa hoàn thành | Tính chênh lệch giữa kế hoạch mới và reservation cũ; chỉ kiểm tra tồn cho phần tăng. Ghi cùng transaction với sửa đơn. |
| Hủy đơn chưa hoàn thành hoặc xóa cứng đơn còn giữ | Giảm `Reserved`, không tăng `OnHand` vì chưa xuất kho. |
| Hoàn thành đơn | Chốt lượng thực dùng, tạo duy nhất một `ORDER_ISSUE`, giảm `OnHand` và `Reserved` cùng transaction với trạng thái `COMPLETED`. |
| Xóa cứng đơn đã hoàn thành | Không tự nhập lại kho; phiếu xuất vẫn tồn tại với `OrderCodeSnapshot`, `OrderId` chuyển `NULL`. Hoàn hàng thực tế phải tạo phiếu `RETURN` riêng. |

Trước khi hoàn thành, nếu thực dùng khác lượng đã giữ, cập nhật kế hoạch và điều chỉnh reservation theo chênh lệch trong cùng transaction ghi phiếu xuất. Số `OnHand` trong giai đoạn đơn đang xử lý vẫn bao gồm hàng on hold; màn nhận đơn dùng `Available` để quyết định có đủ nguyên liệu. Sản phẩm chưa có định mức phải được cấu hình trước khi dùng trong đơn có theo dõi kho; các dòng sản phẩm nhập tay phải được khai nguyên liệu thủ công trước khi giữ. Dòng không dùng nguyên liệu cần đánh dấu rõ, tránh mặc định coi là đủ kho. Khi duyệt yêu cầu công khai có dòng placeholder `Hoa theo yêu cầu`, nhân viên phải chốt sản phẩm/kế hoạch nguyên liệu trước khi chuyển sang `CREATED`.

Đơn nhập từ Excel có thể mang trạng thái `COMPLETED` trong quá khứ nhưng không có định mức hoặc kế hoạch nguyên liệu. Không tự trừ kho cho dữ liệu cũ khi triển khai. Chốt một thời điểm bắt đầu quản lý kho và đánh dấu các đơn import lịch sử là không theo dõi kho; các đơn import mới muốn tham gia kho phải bổ sung kế hoạch nguyên liệu hoặc được xử lý qua bước duyệt thủ công.

## API, quyền và giao diện

- API quản lý nguyên liệu: danh sách có tìm kiếm, tạo/sửa/ngừng dùng; xem số dư và ngưỡng cảnh báo.
- API định mức theo sản phẩm: đọc và lưu danh sách nguyên liệu cho một sản phẩm. Đơn vị và lượng được backend kiểm tra.
- API kho: nhập, kiểm kê/điều chỉnh, xem phiếu và lịch sử theo nguyên liệu/khoảng ngày; không cho sửa/xóa phiếu đã ghi sổ.
- API đơn hàng: trả kế hoạch và tình trạng giữ kho trong chi tiết; tạo/sửa/duyệt/hủy/hoàn thành cập nhật kho atomically. Cả luồng sửa toàn bộ đơn (`PUT`) và cập nhật trạng thái (`PATCH`) phải đi qua cùng quy tắc kho. Không để frontend tự gọi hai API độc lập để hoàn thành đơn và xuất kho.
- Frontend: đổi tên menu **Sản phẩm** thành **Quản lý sản phẩm**. Trang `/products` có hai tab **Sản phẩm bán** và **Nguyên liệu**; tab Nguyên liệu dùng card/grid, tìm kiếm, phân trang và modal thêm/sửa tương tự tab Sản phẩm bán. Tab này hiển thị `OnHand`/`Reserved`/`Available`, cảnh báo thấp và có lối vào nhập kho, kiểm kê, lịch sử. Tab Sản phẩm bán có phần định mức. Trang tạo/chi tiết đơn hiển thị nguyên liệu gợi ý, cho chỉnh số lượng và báo thiếu trước khi lưu.
- Giữ permission `products` cho tab Sản phẩm bán; thêm `materials` cho tab Nguyên liệu và action `materials-manage`/`inventory-manage`/`inventory-adjust`. Menu cha hiển thị khi người dùng có ít nhất một quyền xem tab; tab không có quyền được ẩn và URL truy cập trực tiếp vẫn bị backend chặn. `Admin` bypass theo pattern hiện có.

## Thiết kế giao diện chi tiết

Giữ ngôn ngữ giao diện hiện tại: Nuxt page dùng `page-stack`/`page-title`, Ant Design Vue `a-card`. Menu trái có một mục **Quản lý sản phẩm**. Trang `/products` mặc định mở tab **Sản phẩm bán** để giữ hành vi và link cũ; tab **Nguyên liệu** lưu trong URL `?tab=materials` để tải lại/chia sẻ link vẫn đúng tab. Nếu chỉ có quyền `materials`, mở menu cha sẽ chọn tab Nguyên liệu. Phiếu kho và lịch sử là màn phụ mở từ tab Nguyên liệu; khi vào các màn phụ, menu cha vẫn được chọn.

### Tab Nguyên liệu `/products?tab=materials`

```text
Quản lý sản phẩm
[ Sản phẩm bán ] [ Nguyên liệu ]
Nguyên liệu                 [+ Nguyên liệu] [Nhập kho] [Kiểm kê] [Lịch sử kho]
Tìm tên/mã...   Nhóm v   Trạng thái v   [Chỉ hiện sắp hết]
[Nguyên liệu sắp hết: 3] [Đơn đang giữ kho: 12] [Thiếu kho: 1]

┌ Hoa hồng đỏ ─────────────┐  ┌ Giấy gói trắng ──────────┐
│ Mã: HOA-HONG-DO · cành   │  │ Mã: GIAY-TRANG · tờ      │
│ Có thể dùng: 80           │  │ Có thể dùng: 3  Sắp hết   │
│ Tồn: 100  Đang giữ: 20    │  │ Tồn: 18  Đang giữ: 15     │
│ Ngưỡng: 30   [Sửa] [Xem]  │  │ Ngưỡng: 10  [Sửa] [Xem]  │
└───────────────────────────┘  └───────────────────────────┘
```

- Grid có phân trang, ô tìm kiếm và nút **+ Nguyên liệu** giống tab Sản phẩm bán. Mỗi card có tên, mã, đơn vị, tồn thực tế, đang giữ, có thể dùng, ngưỡng cảnh báo và hành động **Sửa/Xem**. Không cần ảnh nguyên liệu trong giai đoạn đầu.
- Chỉ số **Có thể dùng** là số nổi bật để nhân viên quyết định nhận đơn. Màu cảnh báo dùng khi `Available <= MinStock`; số âm do kiểm kê thiếu hàng có nhãn **Thiếu kho cần xử lý**.
- Chọn một nguyên liệu mở drawer chi tiết: số dư, các đơn đang giữ (mã đơn, lượng giữ, ngày giao), và lịch sử phiếu nhập/xuất/điều chỉnh. Từ đây có thể lọc lịch sử theo ngày; ngày trống nghĩa là toàn bộ lịch sử.
- **Thêm/Sửa nguyên liệu** dùng modal: tên, nhóm, đơn vị gốc, ngưỡng cảnh báo; hệ thống tự động sinh mã SKU duy nhất từ tên khi tạo mới. Không cho đổi đơn vị gốc sau khi đã có phiếu hoặc reservation; nguyên liệu có lịch sử chỉ được ngừng dùng.
- **Nhập kho** dùng drawer có nhiều dòng nguyên liệu, lượng nhập, đơn vị nhập, hệ số quy đổi, lượng tăng theo đơn vị gốc và ghi chú. Bước xác nhận hiển thị trước/sau của `OnHand`; ghi sổ xong phiếu chỉ đọc.
- **Kiểm kê/Điều chỉnh** yêu cầu nhập số thực đếm được và lý do; hiển thị chênh lệch trước khi xác nhận. Chỉ người có `inventory-adjust` được ghi phiếu này.
- Nút **Lịch sử kho** mở trang `/inventory/history` có danh sách phiếu nhập, xuất theo đơn, trả lại, kiểm kê và bộ lọc nguyên liệu/loại/ngày/người thao tác. Mỗi phiếu có mã, trạng thái, dòng nguyên liệu, mã đơn liên quan và thời gian Việt Nam; nút quay lại đưa về tab Nguyên liệu.
- Trên mobile, hai tab **Sản phẩm bán** và **Nguyên liệu** chia đều một hàng, không cuộn ngang. Tab Sản phẩm bán giữ grid mobile hiện tại; tab Nguyên liệu dùng card rộng một cột để đọc rõ ba số kho. Ô tìm kiếm rộng toàn màn, bộ lọc xuống hàng; nút **+ Nguyên liệu** là hành động chính, **Nhập kho / Kiểm kê / Lịch sử kho** nằm trong menu thao tác gọn. Kiểm tra ở chiều rộng 320, 375 và 768 px để không tràn ngang.

```text
Mobile 320 px
Quản lý sản phẩm
[ Sản phẩm bán ][ Nguyên liệu ]
[ Tìm tên hoặc mã nguyên liệu... ]
[ + Nguyên liệu ] [ Thao tác ⋯ ]
┌ Hoa hồng đỏ · cành ─────────┐
│ Có thể dùng: 80             │
│ Tồn: 100   Đang giữ: 20     │
│ Ngưỡng: 30          [Xem]   │
└─────────────────────────────┘
```

### Tab Sản phẩm bán `/products`

Trong modal sửa sản phẩm hiện có, thêm phần **Định mức nguyên liệu cho 1 sản phẩm**: danh sách nguyên liệu có ô tìm kiếm, số lượng và đơn vị gốc. Ví dụ `1 bó Hồng đỏ = 5 cành hồng đỏ + 2 tờ giấy + 1 m ruy băng`. Khi sửa định mức, chỉ các đơn tạo/sửa kế hoạch sau đó mới nhận mẫu mới; các đơn đang giữ giữ snapshot riêng.

### Tạo và sửa đơn `/orders/new`, `/orders/{id}`

Sau card **Sản phẩm trong đơn**, thêm card **Nguyên liệu dự kiến**. Chọn sản phẩm và số lượng sẽ gợi ý tổng nguyên liệu từ định mức, gộp nguyên liệu trùng nhau. Mỗi dòng hiển thị `Cần dùng`, `Có thể dùng`, `Sau khi giữ` và nút sửa lượng cho riêng đơn. Dòng sản phẩm nhập tay phải khai nguyên liệu thủ công; nếu không dùng nguyên liệu, nhân viên chọn rõ **Không dùng nguyên liệu**.

Trước nút **Tạo đơn/Lưu**, hiển thị tóm tắt `Sẽ giữ X nguyên liệu`; các dòng thiếu có màu đỏ và nêu số thiếu. UI kiểm tra trước để dễ hiểu, nhưng backend vẫn kiểm tra lại atomically khi lưu vì tồn có thể đổi trong lúc hai nhân viên thao tác. Nếu lưu thất bại vì thiếu, giữ nguyên form và cập nhật số khả dụng mới. Người có quyền `orders` nhìn thấy lượng khả dụng cần thiết trên form dù không có quyền quản lý phiếu kho.

### Chi tiết đơn và hoàn thành

- Đơn `PENDING_APPROVAL`: nút hiện tại **Duyệt** mở modal **Chốt sản phẩm và nguyên liệu**, cho chỉnh placeholder `Hoa theo yêu cầu`; chỉ khi đủ kho mới duyệt và giữ. Không tạo reservation khi khách mới gửi form.
- Đơn `CREATED`/`PROCESSING`/`DELIVERED`: card **Nguyên liệu đang giữ** hiển thị từng nguyên liệu và tổng lượng giữ, kèm nút **Chỉnh nguyên liệu**. Sửa tăng/giảm lượng giữ có xác nhận chênh lệch.
- Nút **Hoàn thành** mở một modal gồm thanh toán nốt hiện có và phần **Nguyên liệu thực dùng**. Mặc định bằng lượng đã giữ; nhân viên sửa nếu thực tế khác. Màn xác nhận tóm tắt tiền nhận, lượng xuất và tồn sau xuất. Một lần xác nhận gọi một API nghiệp vụ; backend cập nhật thanh toán, trạng thái, phiếu xuất và số dư cùng transaction.
- Sau hoàn thành, card chuyển thành **Đã xuất kho** và có link tới phiếu kho; không còn nút chỉnh lượng. Hủy trước khi hoàn thành nhả lượng giữ. Xóa đơn đã hoàn thành không làm mất phiếu xuất.

## Luồng thao tác của nhân viên

1. Quản lý tạo danh mục nguyên liệu, chọn đơn vị gốc và nhập tồn đầu kỳ sau kiểm kê.
2. Quản lý cấu hình định mức trên các sản phẩm bán hàng. Khi nhập thêm hàng, tạo phiếu nhập kho; số `OnHand` và `Available` tăng.
3. Nhân viên tạo đơn, kiểm tra nguyên liệu gợi ý, chỉnh theo bó hoa thực tế và bấm **Tạo đơn**. Hệ thống giữ kho, `Reserved` tăng và `Available` giảm; `OnHand` chưa đổi.
4. Nếu khách gửi form công khai, đơn nằm ở `PENDING_APPROVAL`. Nhân viên chốt sản phẩm/nguyên liệu rồi duyệt; lúc đó mới giữ kho.
5. Khi thay đổi bó hoa, nhân viên sửa kế hoạch; hệ thống chỉ giữ thêm hoặc nhả phần chênh lệch. Hủy đơn thì nhả toàn bộ.
6. Khi giao dịch kết thúc, nhân viên mở **Hoàn thành**, xác nhận tiền và lượng thực dùng. Hệ thống tạo một phiếu xuất, giảm `OnHand`, giảm `Reserved`; `Available` thường không đổi nếu lượng thực dùng bằng lượng đã giữ.
7. Quản lý mở tab **Nguyên liệu** trong **Quản lý sản phẩm**, vào **Lịch sử kho** để đối chiếu đơn nào đã giữ/xuất và xử lý cảnh báo thiếu bằng nhập kho hoặc điều chỉnh có lý do.

## Các bước triển khai

1. **Nền dữ liệu và nhập kho:** thêm bảng/model/DTO/repository/service/API cho nguyên liệu, số dư và phiếu nhập, điều chỉnh; cập nhật `AppDbContext`, `DbBootstrapper` bằng SQL additive/idempotent cho PostgreSQL hiện hữu. Có quy trình nhập tồn đầu kỳ sau khi kiểm kê thực tế.
2. **Định mức và kế hoạch theo đơn:** thêm công thức sản phẩm, snapshot nguyên liệu từng đơn và UI chỉnh theo đơn. Dùng `Available` để giữ kho khi tạo/duyệt, xử lý chênh lệch khi sửa và giải phóng khi hủy/xóa.
3. **Xuất kho khi hoàn thành:** tích hợp `OrderService` với kho qua Application contract; repository Infrastructure thực hiện transaction PostgreSQL cho trạng thái đơn, phiếu xuất, số dư và reservation. Chặn ghi trùng khi retry hoặc gọi song song.
4. **Màn hình và báo cáo:** hiển thị số dư/cảnh báo, lọc lịch sử, kế hoạch ở trang đơn và trang sản phẩm. Kiểm tra quyền, thông báo thiếu kho và thao tác trên mobile.
5. **Triển khai dữ liệu cũ:** sao lưu PostgreSQL, chạy bootstrap schema, nhập tồn đầu kỳ, rà các đơn đang mở tại thời điểm chuyển đổi. Chỉ bắt đầu tự giữ/trừ kho cho đơn đã được gắn kế hoạch nguyên liệu sau thời điểm kích hoạt; không backfill các đơn đã hoàn thành.

Các file dự kiến chịu trách nhiệm: entity mới trong `backend/FlowerShop.Domain/Entities`; DTO, contract, service và repository interface trong `backend/FlowerShop.Application`; triển khai repository, `AppDbContext` và `DbBootstrapper` trong `backend/FlowerShop.Infrastructure`; controller mới cho nguyên liệu/kho và mở rộng `OrdersController` trong `backend/FlowerShop.Api`. Frontend giữ route `frontend/pages/products.vue` làm trang hai tab, tách nội dung tab sản phẩm hiện có và tab nguyên liệu thành component để page không phình to; thêm trang `frontend/pages/inventory/history.vue`, cập nhật `frontend/pages/orders/new.vue`, `frontend/pages/orders/[id].vue` và menu/quyền trong `frontend/layouts/default.vue`. Cập nhật `docs/business-rules.md`, `docs/order-flow.md`, `docs/product-flow.md`, `docs/service-ownership.md` khi triển khai.

Tiêu chí nghiệm thu mẫu: tồn 12 cành hồng; sản phẩm cần 5 cành/bó. Tạo đơn 2 bó giữ 10 cành, hiển thị `OnHand=12`, `Reserved=10`, `Available=2`. Đơn mới cần thêm 5 cành bị chặn. Hoàn thành đơn đầu tạo một phiếu xuất 10 cành và hiển thị `OnHand=2`, `Reserved=0`, `Available=2`. Gọi lại hoàn thành không tạo phiếu thứ hai. Nếu hủy trước hoàn thành, `OnHand` vẫn là 12 và `Reserved` về 0.

Các kiểm thử cần có: hai đơn đặt đồng thời không giữ quá tồn; sửa tăng/giảm lượng giữ; form công khai rồi duyệt; đơn nhập tay; hủy/xóa đơn còn giữ; hoàn thành gọi lặp chỉ xuất một lần; số dư sau hoàn thành; chỉnh thực dùng; xóa đơn đã hoàn thành vẫn giữ phiếu; permission; bootstrap trên database cũ. Chạy backend test, frontend generate và kiểm tra thủ công các luồng tạo/sửa/duyệt/hoàn thành trước khi deploy.
