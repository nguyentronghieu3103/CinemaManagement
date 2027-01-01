# Kế hoạch tích hợp AI Trợ lý Vận hành (Staff POS Copilot) — WinForms Nhân viên

Tài liệu tổng hợp **6 tính năng AI** áp dụng riêng cho ứng dụng **WinForms Nhân viên (Staff POS)** của hệ thống **Storyline Cinema**, vừa hỗ trợ xử lý công việc thực tế tại quầy, vừa tích hợp chatbox hỏi-đáp nghiệp vụ nội bộ.

> **Mục tiêu cốt lõi:** Tận dụng lại hạ tầng AI đã có sẵn trên `Cinema.Web` (**Groq 120B `openai/gpt-oss-120b` → fallback `llama-3.3-70b-versatile` → Gemini → SQL Live DB**), phản hồi nhanh (< 1 giây), chi phí **0 đồng**, và **không chỉnh sửa bất kỳ file nào của Quản lý & Admin** để đảm bảo 0% xung đột Git.

---

## 1. AI Bán vé nhanh bằng ngôn ngữ tự nhiên (Quick-Order & Tự chọn ghế đẹp)

- **Vị trí tích hợp:** Màn hình **Bán vé (`TicketSales`)** — thêm ô nhập lệnh nhanh AI phía trên danh sách suất chiếu.
- **Tình huống thực tế:** Khách đứng trước quầy nói nhanh: *"Cho anh 2 vé VIP phim Coco tối nay với 1 combo đôi"* hoặc *"3 ghế ngồi cạnh nhau phim hoạt hình cho trẻ em"*.
- **Cách AI xử lý công việc:**
  1. Phân tích ý định từ câu tiếng Việt tự nhiên (tên phim/thể loại, khung giờ, số lượng vé, loại ghế, bắp nước/combo).
  2. Truy vấn dữ liệu suất chiếu & sơ đồ ghế còn trống thực tế trong SQL Server.
  3. Tự động chọn **cụm ghế liền kề đẹp nhất** (ưu tiên hàng giữa, tránh bỏ sót ghế lẻ).
  4. Mở thẳng sơ đồ ghế đã tick sẵn ghế và thêm sẵn combo vào giỏ để nhân viên đối chiếu với khách rồi thu tiền.

---

## 2. AI Soi lệch tiền mặt & Soạn giải trình kết ca (Shift Variance Copilot)

- **Vị trí tích hợp:** Màn hình **Quản lý ca (`ShiftManagement`)** — thêm nút **✨ AI Kiểm tra lệch ca** cạnh ô ghi chú bàn giao ca.
- **Tình huống thực tế:** Cuối ca nhân viên đếm tiền mặt bị lệch (thừa/thiếu), phải tự rà từng hóa đơn và nghĩ lý do giải trình gửi Quản lý.
- **Cách AI xử lý công việc:**
  1. Quét toàn bộ giao dịch trong ca hiện tại (tiền mặt, VNPAY, hoàn tiền mặt).
  2. Khoanh vùng các hóa đơn có số tiền trùng hoặc gần khớp khoản chênh lệch (ví dụ: nghi ngờ nhầm phương thức thanh toán VNPAY ↔ Tiền mặt, hoặc sót tiền thối).
  3. Tự động soạn sẵn đoạn **lý do giải trình chuẩn nghiệp vụ** điền vào ô ghi chú để nhân viên xem/sửa trước khi bấm Chốt ca.

---

## 3. AI Gợi ý bán chéo & Tối ưu quyền lợi hội viên (Smart Upsell)

- **Vị trí tích hợp:** Màn hình **Thanh toán POS (`PaymentView`)** — hiển thị khung gợi ý gọn 1–2 dòng theo thời gian thực.
- **Tình huống thực tế:** Lúc cao điểm thu ngân dễ quên mời thêm combo phù hợp hoặc quên nhắc khách hội viên đang có điểm thưởng.
- **Cách AI xử lý công việc:**
  1. Đọc giỏ hàng hiện tại (số vé, loại ghế Thường/VIP/Sweetbox, combo đã chọn) + thông tin hội viên đang gắn (hạng thẻ, số điểm khả dụng).
  2. Gợi ý ngay câu tư vấn ngắn gọn cho thu ngân nói với khách.
  3. *Ví dụ:* *"Khách mua ghế đôi Sweetbox — gợi ý thêm Combo Đôi 50.000đ; khách đang có 1.200 điểm (hạng Silver), có thể nhắc khách đổi quà hoặc dùng điểm giảm giá."*

---

## 4. AI Hỗ trợ Hủy vé & Xử lý sự cố tại cổng Soát vé

- **Vị trí tích hợp:** Màn hình **Hóa đơn / Yêu cầu hoàn vé (`Orders`)** và **Soát vé (`TicketCheckIn`)**.
- **Cách AI xử lý công việc:**
  - **Ở màn Yêu cầu hoàn vé / Hoàn tác soát vé:** Thêm nút **✨ AI Soạn lý do chuẩn** — nhân viên nhập vắn tắt (vd *"khách sốt đổi ý"*, *"quét nhầm ghế A2"*) → AI viết lại thành lý do đầy đủ, rõ ràng để Quản lý duyệt nhanh.
  - **Ở màn Soát vé:** Khi quét QR bị từ chối (`Sai suất`, `Chưa tới giờ vào rạp`, `Vé đang chờ hoàn`, `Vé đã sử dụng`), AI hiện ngay **câu giải thích lịch sự + bước xử lý tiếp theo** để nhân viên ứng xử chuẩn mực với khách.

---

## 5. Thanh điều hướng nhanh & Nút hành động trực tiếp (Action Copilot)

- **Vị trí tích hợp:** Tích hợp chung trong thanh công cụ Staff (`MainForm`) và gắn trực tiếp bên dưới các phản hồi của AI.
- **Cách AI xử lý công việc:**
  - Thay vì chỉ trả về chữ thuần, AI trả kèm **Action Button** có thể bấm trực tiếp trong WinForms:
    - Mở thẳng một suất chiếu cụ thể ở màn **Bán vé**.
    - Chuyển nhanh sang tab **Soát vé** kèm mã vé cần kiểm tra.
    - Mở nhanh hồ sơ **Thành viên** theo số điện thoại hoặc email.
    - Mở nhanh đơn hàng ở màn **Hóa đơn** để xử lý in lại vé / yêu cầu hoàn vé.

---

## 6. Chatbox Trợ lý AI Nội bộ (`Bé Bắp POS` — mở nhanh bằng phím `F1`)

- **Vị trí tích hợp:** Thanh trượt (side panel) gắn gọn bên phải màn hình `MainForm` của Staff, hỗ trợ đóng/mở bằng nút trên thanh trên cùng hoặc phím tắt `F1`.
- **Tình huống thực tế:** Nhân viên mới hoặc khi quầy đông cần hỏi nhanh thông tin mà không muốn chuyển qua lại nhiều màn hình.
- **Chức năng chính của Chatbox:**
  1. **Hỏi-đáp trực tiếp trên dữ liệu sống từ SQL Server:** Tra suất chiếu còn nhiều ghế, giá vé theo định dạng/loại ghế, combo đang bán, tra nhanh tình trạng mã đơn hoặc điểm hội viên theo SĐT.
  2. **Hỏi đáp quy trình & chính sách rạp:** Quy định hoàn/hủy vé, khung giờ mở cửa soát vé, cách tích điểm và thăng hạng hội viên.
  3. **Trí nhớ hội thoại ngắn hạn:** Nhớ ngữ cảnh 6 lượt gần nhất để nhân viên hỏi nối tiếp tự nhiên.
  4. **Nút gợi ý nhanh (Quick Prompts):** Các câu hỏi mẫu bấm 1 chạm (*"Suất sắp chiếu"*, *"Tra mã đơn"*, *"Chính sách hoàn vé"*, *"Kiểm tra ca hiện tại"*).
  5. **Gắn kèm Action Button:** Từ kết quả chat, nhân viên bấm 1 nút là thực thi ngay thao tác điều hướng ở mục 5.

---

## Kiến trúc kỹ thuật & Cam kết an toàn

### 1. Luồng dữ liệu chuẩn (không gọi SQL trực tiếp từ WinForms)
```text
Staff WinForms (MainForm + Features/PosAi)
    │  HTTP REST (JWT Staff Session)
    ▼
Cinema.Web — InternalPosAiController (/api/internal/pos/ai/*)
    │
    ▼
Cinema.BLL — PosAiAssistantService
    ├── Truy vấn dữ liệu sống (SQL Server qua CinemaDbContext)
    └── Gọi LLM (Groq openai/gpt-oss-120b → llama-3.3-70b → Gemini → Fallback nội bộ)
```

### 2. Nguyên tắc an toàn tài chính (Human-in-the-loop)
- AI **chỉ được phép** đọc dữ liệu, phân tích, chọn sẵn ghế/combo, điền sẵn ghi chú và điều hướng màn hình.
- AI **tuyệt đối không tự ý** bấm thanh toán, tự duyệt hoàn tiền hay tự chốt ca. Nhân viên luôn là người kiểm tra và bấm xác nhận cuối cùng.

### 3. Phạm vi file dự kiến (0% xung đột Git với Quản lý & Admin)
- **Tạo mới hoàn toàn:**
  - `src/Cinema.BLL/Services/PosAiAssistantService.cs`
  - `src/Cinema.Web/Controllers/InternalPosAiController.cs`
  - `src/Cinema.WinForms/Forms/MainForm.Ai.cs`
  - `src/Cinema.WinForms/Features/PosAi/` (Chatbox panel, Quick-Order bar, Shift Variance dialog, DTO/Client helper)
- **Chỉnh sửa tối thiểu (chỉ trong phần Staff):**
  - Móc nối nút mở `F1` trong `MainForm.cs` và các nút `✨ AI` nhỏ ở màn Bán vé, Thanh toán, Soát vé, Hóa đơn, Quản lý ca.
- **Không đụng vào:** Toàn bộ file của `AdminForm*`, `ManagementForm*`, `Features/Administration/*`, `Features/Reports/*`, `Features/ShowtimeManagement/*`.

---

## Lộ trình triển khai đề xuất

| Giai đoạn | Hạng mục | Mức độ ưu tiên |
| :--- | :--- | :--- |
| **Giai đoạn 1 (Nền tảng)** | Backend `PosAiAssistantService` + `InternalPosAiController` + **Mục 6 (Chatbox F1)** + **Mục 5 (Action Buttons)** | Cao nhất |
| **Giai đoạn 2 (Điểm nhấn demo)** | **Mục 1 (Bán vé nhanh Quick-Order)** + **Mục 2 (Soi lệch tiền mặt kết ca)** | Rất cao |
| **Giai đoạn 3 (Hoàn thiện quầy)** | **Mục 3 (Gợi ý bán chéo lúc thanh toán)** + **Mục 4 (Soạn lý do hủy vé & xử lý lỗi soát vé)** | Trung bình |
