# Báo cáo cập nhật chức năng Admin — CinemaManagement

**Ngày 01/01/2027** · Nhánh `chinh-sua-chuc-nang-admin` · Bản gốc `dev` tại `bb1f519`

Menu Admin giảm từ **16 xuống 8 mục**. Nhóm đã gộp các màn hình liên quan, bỏ phần đối soát đơn Web cũ khỏi WinForms và giữ Duyệt ca ở giao diện Quản lý.

## 1. Menu sau chỉnh sửa

| Nhóm | Mục trên menu | Cách sử dụng |
|---|---|---|
| Tài khoản | Tài khoản & phân quyền | Hai tab Tài khoản và Phân quyền |
| Danh mục | Danh mục phim | Giữ nguyên |
| Danh mục | Nhà phát hành | Giữ nguyên |
| Danh mục | Phòng chiếu | Giữ nguyên sơ đồ ghế |
| Cấu hình | Cấu hình rạp | Hai tab Thông tin rạp và Chính sách rạp |
| Giám sát | Nhật ký hoạt động | Mở trực tiếp, đã bỏ tab Nhật ký lỗi |
| Giám sát | Duyệt hoàn tiền | Giữ bước duyệt của Admin khi Quản lý tạo yêu cầu |
| Giám sát | Đối soát VNPAY | Mở trực tiếp màn hình VNPAY |

Mỗi tab tải dữ liệu khi mở lần đầu. Khi chuyển tab trong cùng mục, ứng dụng giữ nội dung đang nhập. Khi chuyển sang mục khác, ứng dụng đóng màn hình hiện tại.

## 2. Những thay đổi nhóm cần lưu ý

- Đã gỡ **Quản trị dữ liệu** (sao lưu, phục hồi và bảo trì), **Nhật ký lỗi** và **Hệ thống & API** khỏi giao diện Admin. API, bản sao lưu và dữ liệu nhật ký vẫn được giữ nguyên.
- **Duyệt ca** đã được gỡ khỏi menu Admin. Quản lý tiếp tục dùng màn hình Duyệt ca hiện có. Quyền Admin ở API vẫn giữ nguyên.
- **Đối soát đơn Web cũ** đã được gỡ khỏi WinForms. Cơ sở dữ liệu trên máy phát triển có 0 đơn cũ chờ xử lý tại thời điểm kiểm tra. API phía máy chủ và lịch sử giao dịch vẫn được giữ lại. Nếu nhóm dùng cơ sở dữ liệu khác, cần kiểm tra số đơn còn chờ trước khi triển khai.
- **Thông tin đăng nhập** chỉ hiển thị tên tài khoản ở thanh trên. Đã bỏ tên tài khoản lặp ở thanh dưới, dòng “Đã đăng nhập (Admin)” và liên kết đăng xuất cũ. Nút Đăng xuất vẫn hoạt động theo luồng hiện có.

## 3. Khởi động ứng dụng trên máy phát triển

- Khi chạy cấu hình `Cinema.WinForms + API`, WinForms có thể gửi yêu cầu trước khi Cinema.Web mở cổng 7280. Với yêu cầu tải logo và đăng nhập trên máy cục bộ, WinForms thử lại sau mỗi 400 ms nếu kết nối bị từ chối. Tổng thời gian chờ mặc định là 15 giây.
- Cấu hình SQL Server riêng của máy phát triển được giữ ở local. Thành viên dùng SQL Server khác SQLEXPRESS cần kiểm tra chuỗi kết nối trên máy của mình.

## 4. Kết quả kiểm tra và việc còn lại

| Nội dung | Kết quả |
|---|---|
| Build WinForms sau khi tinh gọn menu | Thành công, 0 lỗi, 0 cảnh báo |
| Kiểm tra mã nguồn menu | Admin còn 8 mục, Quản lý vẫn mở được màn hình Duyệt ca theo cấu hình |
| Kiểm tra kết nối SQL Server và khởi động Cinema.Web | Truy vấn được dữ liệu phân quyền, trang chủ trả HTTP 200 |
| Mô phỏng máy chủ mở cổng trễ 900 ms | Yêu cầu tải logo thử lại thành công |
| Kiểm thử trực tiếp toàn bộ giao diện sau chỉnh sửa | Chưa hoàn tất |

Trước khi merge, cần chạy thử bằng hai vai trò Admin và Quản lý, kiểm tra chuyển tab khi đang nhập liệu, xác nhận Duyệt ca chỉ xuất hiện ở giao diện Quản lý và kiểm tra lại luồng duyệt hoàn tiền cùng đối soát VNPAY.
