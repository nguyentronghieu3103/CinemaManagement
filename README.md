# CinemaManagement

## Chạy dự án

1. Cài .NET 10 SDK và SQL Server. Chạy các file trong `databases/` theo thứ tự số trên cùng kết nối hoặc chọn database `CinemaManagement` trước khi chạy từng file. Các script dữ liệu demo là tùy chọn.
2. Với database hiện có, chạy các script còn thiếu đến `15_Align_Refunds_And_Reservations.sql` trước khi cập nhật ứng dụng.
3. Cấu hình `ConnectionStrings:CinemaManagement` cho `Cinema.Web`. Có thể dùng profile `Cinema.WinForms + API` trong solution.

Đặt vé và mua thêm bắp nước trực tuyến dùng VNPAY Sandbox. Cấu hình `Vnpay:TmnCode`, `Vnpay:HashSecret`, `Vnpay:ReturnUrl` và IPN `/payments/vnpay/ipn` với cổng sandbox. IPN xác nhận giao dịch trước khi hệ thống ghi nhận đã trả tiền. Đơn miễn phí có thể hoàn tất ngay. Màn **Đối soát VNPAY** trong WinForms ghi nhận kết quả kiểm tra hoặc khoản hoàn đã thực hiện ngoài ứng dụng.

Sau khi nâng cấp, vào **Quản trị → Đối soát đơn Web cũ** để kiểm tra chứng từ của các đơn bị đánh dấu. Đơn đang chờ xác minh bị khóa sử dụng vé, mua thêm và hoàn tiền. Nếu xác nhận chưa thu, hệ thống hủy vé chưa sử dụng và giữ lại nhật ký đối soát.

Khi hủy suất vì sự cố, quản lý nhập lý do trong màn hình lịch chiếu. Hệ thống đóng bán, đóng soát vé và tạo yêu cầu hoàn toàn bộ cho các đơn đã xác minh thanh toán. Một người có quyền duyệt khác xác nhận yêu cầu. Nhân viên ghi nhận tiền mặt hoặc nhập mã giao dịch của khoản hoàn qua ngân hàng đã thực hiện. Báo cáo ghi khoản thu theo ngày thanh toán và khoản hoàn theo ngày thực chi.
