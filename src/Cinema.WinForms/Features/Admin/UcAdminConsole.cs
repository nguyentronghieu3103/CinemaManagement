using System.Drawing;
using System.Windows.Forms;
using Cinema.WinForms.ApiClients;

namespace Cinema.WinForms.Features.Admin;

/// <summary>Admin desktop shell matching the supplied wireframes.</summary>
public sealed class UcAdminConsole : UserControl
{
    private readonly InternalAdminApiClient? api;
    private readonly Panel host = new() { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(14, 10, 14, 10) };
    private readonly Dictionary<string, Button> nav = [];

    public UcAdminConsole() : this(null) { }

    internal UcAdminConsole(InternalAdminApiClient? adminApi)
    {
        api = adminApi;
        BackColor = Color.White; Dock = DockStyle.Fill;
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 184)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var sidebar = BuildSidebar();
        var right = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 30)); right.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); right.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
        right.Controls.Add(new Label { Text = "Hoàng Gia Huy · ADMIN     ◉ 16:29:15     ◉ Giao diện     ↪ Đăng xuất", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(0, 0, 12, 0), Font = new Font("Segoe UI", 7.5F), ForeColor = Color.FromArgb(70, 80, 95) }, 0, 0);
        right.Controls.Add(host, 0, 1);
        right.Controls.Add(new Label { Text = "Máy chủ SRV-01 · Phiên bản 1.0 | Dữ liệu minh họa", Dock = DockStyle.Fill, Padding = new Padding(10, 6, 0, 0), Font = new Font("Segoe UI", 7F), ForeColor = Color.Gray }, 0, 2);
        root.Controls.Add(sidebar, 0, 0); root.Controls.Add(right, 1, 0); Controls.Add(root);
        ShowPage("Quản lý tài khoản");
    }

    private Control BuildSidebar()
    {
        var side = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(10, 12, 10, 10) };
        var logo = new PictureBox { Location = new Point(12, 7), Size = new Size(38, 38), SizeMode = PictureBoxSizeMode.Zoom };
        var logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "storyline_logo_128.png");
        if (File.Exists(logoPath)) { using var source = Image.FromFile(logoPath); logo.Image = new Bitmap(source); }
        side.Controls.Add(logo);
        side.Controls.Add(new Label { Text = "CINEMA", Font = new Font("Segoe UI", 10, FontStyle.Bold), AutoSize = true, Location = new Point(57, 17), ForeColor = Color.FromArgb(25, 37, 52) });
        side.Controls.Add(new Panel { BackColor = Color.FromArgb(222, 227, 235), Location = new Point(10, 51), Size = new Size(164, 1) });
        var names = new[] { "Quản lý tài khoản", "Phân quyền", "Danh mục phim", "Nhà phát hành", "Phòng chiếu", "Cấu hình rạp", "Chính sách rạp", "Hệ thống & API", "Nhật ký lỗi", "Nhật ký hoạt động", "Sao lưu & phục hồi", "Bảo trì dữ liệu" };
        var y = 61;
        foreach (var name in names)
        {
            var b = new Button { Text = "  " + name, Tag = name, Location = new Point(4, y), Size = new Size(170, 32), TextAlign = ContentAlignment.MiddleLeft, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Color.FromArgb(70, 82, 97), Font = new Font("Segoe UI", 8F), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0; b.Click += (_, _) => ShowPage((string)b.Tag); side.Controls.Add(b); nav[name] = b; y += 34;
        }
        return side;
    }

    private void ShowPage(string name)
    {
        foreach (var item in nav) { var on = item.Key == name; item.Value.BackColor = on ? Color.FromArgb(226, 239, 255) : Color.White; item.Value.ForeColor = on ? Color.FromArgb(37, 99, 235) : Color.FromArgb(70, 82, 97); item.Value.FlatAppearance.BorderSize = on ? 1 : 0; item.Value.FlatAppearance.BorderColor = Color.FromArgb(120, 170, 255); }
        host.Controls.Clear();
        var page = name switch
        {
            "Quản lý tài khoản" => Accounts(), "Cấu hình rạp" => FormPage("CẤU HÌNH RẠP", ["Tên rạp|Cinema Sài Gòn", "Hotline in trên vé|1900 1234", "Địa chỉ|123 Lê Lợi, Quận 1, TP.HCM", "Mở cửa|08:00 AM", "Đóng cửa|11:30 PM"], "MẪU VÉ IN"),
            "Chính sách rạp" => FormPage("CHÍNH SÁCH RẠP", ["Được hoàn trước giờ chiếu (giờ)|2", "Phí hoàn vé (%)|10", "Hạn hoàn tiền (ngày)|3", "Giữ ghế khi thanh toán (phút)|10", "Check-in sớm (phút)|30", "Ngừng bán sau giờ chiếu (phút)|15"], "CHÍNH SÁCH HIỂN THỊ CHO KHÁCH"),
            "Hệ thống & API" => FormPage("HỆ THỐNG & API NGOÀI", ["CSDL (ConnectionString)|••••••••••••••••", "API Chatbot AI|••••••••••••", "API gửi mail vé|••••••••••••", "API thời tiết|••••••••••••"], "TRẠNG THÁI KẾT NỐI"),
            "Nhật ký lỗi" => Logs(false), "Nhật ký hoạt động" => Logs(true), "Phân quyền" => Permissions(), "Phòng chiếu" => Rooms(), "Sao lưu & phục hồi" => Backup(), "Bảo trì dữ liệu" => Maintenance(), _ => Placeholder(name)
        };
        host.Controls.Add(page);
    }

    private static Control Accounts()
    {
        var page = Page("QUẢN LÝ TÀI KHOẢN"); var layout = TwoColumn(); page.Controls.Add(layout);
        var left = layout.GetControlFromPosition(0, 0)!; var filter = Bar(); filter.Controls.AddRange([Input("Tìm tên, email...", 8, 7, 150), Combo("Mọi vai trò", 164, 7, 112), Combo("Mọi trạng thái", 282, 7, 115), Blue("+ Thêm tài khoản", 404, 7, 120)]); left.Controls.Add(Table(["Tên đăng nhập", "Họ tên", "Vai trò", "Trạng thái"], [["nv01","Nguyễn Văn An","Nhân viên","Hoạt động"],["nv02","Trần Thị Bình","Nhân viên","Hoạt động"],["ql01","Lê Minh Châu","Quản lý","Hoạt động"],["nv03","Phạm Quốc Dũng","Nhân viên","Đã khóa"],["ad01","Hoàng Gia Huy","Admin","Hoạt động"]])); left.Controls.Add(filter);
        Detail(layout.GetControlFromPosition(1,0)!, "CHI TIẾT TÀI KHOẢN", ["Tên đăng nhập|nv01","Họ tên|Nguyễn Văn An","Email|an@rap.vn","Vai trò|Nhân viên"]); return page;
    }

    private static Control FormPage(string title, string[] fields, string sideTitle)
    {
        var page = Page(title); var layout = TwoColumn(); page.Controls.Add(layout); var left = layout.GetControlFromPosition(0, 0)!;
        var form = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(8), BackColor = Color.White };
        foreach (var f in fields) { var x=f.Split('|'); form.Controls.Add(new Label { Text=x[0], AutoSize=true, Font=new Font("Segoe UI",8), ForeColor=Color.DimGray }); form.Controls.Add(new TextBox { Text=x[1], Width=400 }); }
        form.Controls.Add(Blue("LƯU THAY ĐỔI (F2)", 0, 0, 210)); left.Controls.Add(form);
        var note = sideTitle == "TRẠNG THÁI KẾT NỐI" ? "● CSDL                         Tốt\n● API Chatbot AI             Tốt\n● API gửi mail vé             Tốt\n● API thời tiết                 Lỗi" : sideTitle == "MẪU VÉ IN" ? "Cinema Sài Gòn\n123 Lê Lợi, Quận 1, TP.HCM\nHotline: 1900 1234\nCảm ơn quý khách!" : "Vé được hoàn trước giờ chiếu 2 giờ.\nPhí hoàn vé 10%.\nTiền hoàn về trong 3 ngày.";
        var right=layout.GetControlFromPosition(1,0)!; right.Controls.Add(new Label { Text=sideTitle+"\n\n"+note, Dock=DockStyle.Top, Height=160, Padding=new Padding(9), Font=new Font("Segoe UI",8), BorderStyle=BorderStyle.FixedSingle }); return page;
    }

    private static Control Logs(bool audit) { var page=Page(audit?"NHẬT KÝ HOẠT ĐỘNG (AUDIT LOG)":"NHẬT KÝ LỖI (SERILOG)"); var layout=TwoColumn(); page.Controls.Add(layout); var left=layout.GetControlFromPosition(0,0)!; var heads=audit?new[]{"Giờ","Người dùng","Hành động","Đối tượng"}:new[]{"Giờ","Mức độ","Thông báo"}; left.Controls.Add(Table(heads,audit?[["10:02","ql01","Xóa phim","Hành Trình Cuối"],["09:40","ql01","Sửa giá vé","Ghế VIP"]]:[["09:14:02","Error","NullReferenceException tại BookingService.Confirm"],["08:41:37","Warning","Thanh toán QR hết hạn chờ"]])); Detail(layout.GetControlFromPosition(1,0)!,audit?"CHI TIẾT THAO TÁC":"CHI TIẾT LỖI",audit?["Người thực hiện|ql01","Hành động|Xóa phim","Đối tượng|Hành Trình Cuối"]:["Nguồn|/api/booking/confirm","Mức độ|Error","Thông báo|NullReferenceException"]); return page; }
    private static Control Permissions() { var p=Page("PHÂN QUYỀN"); var l=TwoColumn(); p.Controls.Add(l); var left=l.GetControlFromPosition(0,0)!; left.Controls.Add(Table(["Chức năng","Xem","Thêm","Sửa","Xóa"], [["Quản lý tài khoản","✓","✓","✓","✓"],["Cấu hình rạp","✓","","✓",""],["Nhật ký hoạt động","✓","","",""],["Sao lưu & phục hồi","✓","✓","","✓"]])); Detail(l.GetControlFromPosition(1,0)!,"VAI TRÒ",["Vai trò|Quản lý","Phạm vi|Nội bộ"]); return p; }
    private static Control Rooms() { var p=Page("QUẢN LÝ PHÒNG CHIẾU"); var l=TwoColumn(); p.Controls.Add(l); var left=l.GetControlFromPosition(0,0)!; var bar=Bar(); bar.Controls.AddRange([Input("Tìm phòng chiếu...",8,7,150),Combo("Mọi loại màn hình",164,7,135),Blue("+ Thêm phòng",307,7,105)]); left.Controls.Add(RoomSeatMap()); left.Controls.Add(Table(["Phòng","Màn hình","Hàng","Cột","Số ghế","Trạng thái"], [["Phòng 01","2D","10","12","120","Hoạt động"],["Phòng 02","2D","11","12","132","Hoạt động"],["Phòng 03","2D","10","12","120","Hoạt động"],["Phòng 04","3D","10","12","120","Bảo trì"]])); left.Controls.Add(bar); Detail(l.GetControlFromPosition(1,0)!,"THÔNG TIN PHÒNG CHIẾU",["Tên phòng|Phòng 01","Loại màn hình|2D","Số hàng|10","Số cột|12","Trạng thái|Hoạt động"]); return p; }
    private static Control RoomSeatMap() { var box=new Panel{Dock=DockStyle.Top,Height=270,Padding=new Padding(8),BorderStyle=BorderStyle.FixedSingle}; box.Controls.Add(new Label{Text="SƠ ĐỒ GHẾ – PHÒNG 01",Dock=DockStyle.Top,Height=26,Font=new Font("Segoe UI",8,FontStyle.Bold)}); var screen=new Label{Text="MÀN HÌNH CHIẾU",TextAlign=ContentAlignment.MiddleCenter,BackColor=Color.FromArgb(220,235,255),ForeColor=Color.FromArgb(37,99,235),Dock=DockStyle.Top,Height=26}; box.Controls.Add(screen); var seats=new TableLayoutPanel{Location=new Point(95,62),ColumnCount=12,RowCount=10,Size=new Size(250,170)}; for(var i=0;i<12;i++)seats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100/12f)); for(var r=0;r<10;r++){seats.RowStyles.Add(new RowStyle(SizeType.Percent,10)); for(var c=0;c<12;c++){var seat=new Label{Text=r<3?"":"V",TextAlign=ContentAlignment.MiddleCenter,Margin=new Padding(2),Dock=DockStyle.Fill,BackColor=r<3?Color.White:Color.FromArgb(233,226,255),BorderStyle=BorderStyle.FixedSingle,Font=new Font("Segoe UI",6)};seats.Controls.Add(seat,c,r);}} box.Controls.Add(seats); box.Controls.Add(new Label{Text="Tổng 120 ghế · Thường 36 · VIP 60 · Đôi 24",Dock=DockStyle.Bottom,Height=24,BackColor=Color.FromArgb(244,246,248),Padding=new Padding(6),Font=new Font("Segoe UI",8,FontStyle.Bold)}); return box; }
    private static Control Backup() { var p=Page("SAO LƯU & PHỤC HỒI"); var l=TwoColumn(); p.Controls.Add(l); var left=l.GetControlFromPosition(0,0)!; var bar=Bar(); bar.Controls.AddRange([Blue("TẠO BẢN SAO LƯU (.BAK)",8,7,180),Blue("XUẤT SCRIPT SQL",198,7,145)]); left.Controls.Add(Table(["Tệp sao lưu","Thời gian","Dung lượng","Định dạng"], [["Cinema_2026_11_18.bak","18/11/2026 16:10","42 MB",".bak"],["Cinema_2026_11_17.sql","17/11/2026 23:00","18 MB",".sql"]])); left.Controls.Add(bar); Detail(l.GetControlFromPosition(1,0)!,"PHỤC HỒI CSDL",["Tệp được chọn|Chưa chọn","Xác nhận|Nhập mật khẩu"]); return p; }
    private static Control Maintenance() { var p=Page("BẢO TRÌ DỮ LIỆU"); var l=TwoColumn(); p.Controls.Add(l); var list=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(8)}; list.Controls.Add(new Label{Text="Kiểm tra và tối ưu dữ liệu hệ thống",Font=new Font("Segoe UI",9,FontStyle.Bold),AutoSize=true}); list.Controls.Add(Blue("KIỂM TRA TOÀN VẸN DỮ LIỆU",0,0,240)); list.Controls.Add(Blue("DỌN DẸP DỮ LIỆU RÁC",0,0,220)); list.Controls.Add(Blue("TỐI ƯU CƠ SỞ DỮ LIỆU",0,0,220)); l.GetControlFromPosition(0,0)!.Controls.Add(list); Detail(l.GetControlFromPosition(1,0)!,"TRẠNG THÁI BẢO TRÌ",["Lần gần nhất|Chưa có","Kết quả|Sẵn sàng"]); return p; }
    private static Control Placeholder(string text) { var p=Page(text.ToUpper()); p.Controls.Add(new Label{Text="Màn hình đang được hoàn thiện.",Dock=DockStyle.Top,Font=new Font("Segoe UI",9),ForeColor=Color.Gray}); return p; }
    private static Panel Page(string title) { var p=new Panel{Dock=DockStyle.Fill,BackColor=Color.White}; p.Controls.Add(new Label{Text=title,Dock=DockStyle.Top,Height=32,Font=new Font("Segoe UI",10,FontStyle.Bold),ForeColor=Color.FromArgb(30,43,58)}); return p; }
    private static TableLayoutPanel TwoColumn() { var t=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Padding=new Padding(0,34,0,0)};t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,70));t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,30));t.Controls.Add(new Panel{Dock=DockStyle.Fill,Padding=new Padding(0,0,10,0)},0,0);t.Controls.Add(new Panel{Dock=DockStyle.Fill,Padding=new Padding(0,0,0,0)},1,0);return t; }
    private static Panel Bar()=>new(){Dock=DockStyle.Top,Height=42,BackColor=Color.FromArgb(244,247,250)};
    private static TextBox Input(string s,int x,int y,int w)=>new(){Text=s,Location=new Point(x,y),Width=w,Font=new Font("Segoe UI",8)};
    private static ComboBox Combo(string s,int x,int y,int w)=>new(){Text=s,Location=new Point(x,y),Width=w,DropDownStyle=ComboBoxStyle.DropDownList,Font=new Font("Segoe UI",8)};
    private static Button Blue(string s,int x,int y,int w)=>new(){Text=s,Location=new Point(x,y),Size=new Size(w,26),BackColor=Color.FromArgb(37,99,235),ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",8,FontStyle.Bold)};
    private static DataGridView Table(string[] h,string[][] rows){var g=new DataGridView{Dock=DockStyle.Top,Height=170,RowHeadersVisible=false,AllowUserToAddRows=false,ReadOnly=true,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,EnableHeadersVisualStyles=false,BackgroundColor=Color.White};g.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(242,245,248);foreach(var x in h)g.Columns.Add(x,x);foreach(var r in rows)g.Rows.Add(r);return g;}
    private static void Detail(Control c,string title,string[] f){var p=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(8),BorderStyle=BorderStyle.FixedSingle};p.Controls.Add(new Label{Text=title,AutoSize=true,Font=new Font("Segoe UI",8,FontStyle.Bold)});foreach(var x in f){var z=x.Split('|');p.Controls.Add(new Label{Text=z[0],AutoSize=true,Font=new Font("Segoe UI",7),ForeColor=Color.Gray});p.Controls.Add(new TextBox{Text=z[1],Width=210});}p.Controls.Add(Blue("LƯU THAY ĐỔI (F2)",0,0,210));c.Controls.Add(p);}
}
