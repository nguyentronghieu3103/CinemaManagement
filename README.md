# CinemaManagement

## Chạy dự án

1. Cài .NET 10 SDK và SQL Server. Chạy các file trong `databases/` theo thứ tự số trên cùng kết nối hoặc chọn database `CinemaManagement` trước khi chạy từng file. Các script dữ liệu demo là tùy chọn.
2. Với database hiện có, chạy các script còn thiếu đến `17_Reconcile_Disrupted_Refunds.sql` và `19_Grant_Manager_Approval_Permissions.sql` trước khi cập nhật ứng dụng. Script 19 cấp cho Quản lý hai quyền "Duyệt hoàn tiền" và "Duyệt ca"; mỗi database chỉ cấp một lần.
3. Cấu hình `ConnectionStrings:CinemaManagement` cho `Cinema.Web`. Có thể dùng profile `Cinema.WinForms + API` trong solution.

Chạy `20_Allow_Pos_Vnpay_Retries.sql` trước khi cập nhật API và POS. Script giữ lịch sử QR cũ để đối soát khi tạo mã VNPAY mới trên cùng đơn.

Đặt vé và mua thêm bắp nước trực tuyến dùng VNPAY Sandbox. Cấu hình `Vnpay:TmnCode`, `Vnpay:HashSecret`, `Vnpay:ReturnUrl` và IPN `/payments/vnpay/ipn` với cổng sandbox. IPN xác nhận giao dịch trước khi hệ thống ghi nhận đã trả tiền. Đơn miễn phí có thể hoàn tất ngay. Màn **Đối soát VNPAY** trong WinForms ghi nhận kết quả kiểm tra hoặc khoản hoàn đã thực hiện ngoài ứng dụng.

Sau khi nâng cấp, vào **Quản trị → Đối soát đơn Web cũ** để kiểm tra chứng từ của các đơn bị đánh dấu. Đơn đang chờ xác minh bị khóa sử dụng vé, mua thêm và hoàn tiền. Nếu xác nhận chưa thu, hệ thống hủy vé chưa sử dụng và giữ lại nhật ký đối soát.

Khi hủy suất vì sự cố, quản lý nhập lý do trong màn hình lịch chiếu. Hệ thống đóng bán, đóng soát vé và tạo yêu cầu hoàn toàn bộ cho các đơn đã xác minh thanh toán. Một người có quyền duyệt khác xác nhận yêu cầu. Nhân viên ghi nhận tiền mặt hoặc nhập mã giao dịch của khoản hoàn qua ngân hàng đã thực hiện. Báo cáo ghi khoản thu theo ngày thanh toán và khoản hoàn theo ngày thực chi.

Nếu suất bị hủy trong lúc có khoản hoàn đã duyệt, thu ngân đối chiếu giao dịch ngân hàng hoặc sổ quỹ theo mã yêu cầu cũ trước khi chi. Nếu khách đã nhận tiền, dùng chứng từ của lần chi đó để ghi nhận đối soát. Hệ thống chỉ lập thêm yêu cầu cho phần còn thiếu và lưu riêng từng lần chi. Khi nâng cấp từ phiên bản cũ, nếu migration 17 báo hai yêu cầu của cùng đơn đều đã được duyệt, dừng chi các đơn được liệt kê và đối chiếu cả hai yêu cầu với chứng từ thực tế trước khi tiếp tục.

Yêu cầu hoàn thường chưa duyệt hết hạn khi suất bắt đầu. Yêu cầu đã duyệt tiếp tục khóa vé và bắp nước cho đến khi khoản hoàn được ghi nhận hoặc quản lý từ chối. Các voucher đổi bằng điểm được mở lại sau khi hoàn do sự cố. Web và POS quy đổi 100 điểm thành 10.000đ tiền vé.

Chức năng phục hồi trong WinForms chỉ nhận bản sao lưu do ứng dụng xác nhận đúng phiên bản lược đồ. Với bản khác phiên bản, phục hồi vào cơ sở dữ liệu riêng, chạy các migration còn thiếu rồi tạo bản sao lưu mới.
