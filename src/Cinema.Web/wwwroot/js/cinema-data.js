// ============================================================================
// STORYLINE CINEMA - COMPLETE FRONTEND DATA, I18N (VI/EN), TRAILERS, REVIEWS,
// FAVORITES, TICKETS, AUTH, THEME & TOAST ENGINE
// ============================================================================
window.StorylineData = {
    movies: [
        {
            id: "dm4", category: "now", title: "Kẻ Trộm Mặt Trăng 4", englishTitle: "Despicable Me 4",
            age: "C13", ageClass: "age-c13", format: "2D / 3D Atmos", tags: ["2D", "3D"],
            duration: 95, releaseDate: "05/12/2026",
            genre: "Hoạt hình, Hài hước", director: "Chris Renaud",
            cast: "Steve Carell, Kristen Wiig, Will Ferrell",
            language: "Phụ đề & Lồng tiếng",
            room: "Phòng 01", seatsLeft: 82, totalSeats: 140,
            trailerId: "LtNYaH61dXY",
            synopsis: "Gru cùng đại gia đình đón chào quý tử Gru Jr., nhưng cuộc sống yên bình bị đảo lộn khi Maxime Le Mal trốn ngục quyết tâm trả thù cùng biệt đội Mega Minions.",
            poster: "https://image.tmdb.org/t/p/w500/wWba3TaojhK7NdycRhoQpsG0FaH.jpg",
            backdrop: "https://image.tmdb.org/t/p/w1280/wWba3TaojhK7NdycRhoQpsG0FaH.jpg",
            showtimes: [
                { time: "14:15", room: "Phòng 01", format: "2D Lồng tiếng", seatsLeft: 95 },
                { time: "17:00", room: "Phòng 01", format: "2D Phụ đề", seatsLeft: 76 },
                { time: "19:30", room: "Phòng 01", format: "2D Phụ đề", seatsLeft: 82 },
                { time: "21:15", room: "Phòng 02", format: "3D Atmos", seatsLeft: 48 }
            ]
        },
        {
            id: "dune2", category: "now", title: "Dune: Hành Tinh Cát 2", englishTitle: "Dune: Part Two",
            age: "C16", ageClass: "age-c16", format: "2D", tags: ["2D"],
            duration: 166, releaseDate: "01/12/2026",
            genre: "Khoa học viễn tưởng", director: "Denis Villeneuve",
            cast: "Timothée Chalamet, Zendaya, Rebecca Ferguson",
            language: "Tiếng Anh - Phụ đề Việt",
            room: "Phòng 03", seatsLeft: 34, totalSeats: 140,
            trailerId: "Way9Dexny3w",
            synopsis: "Paul Atreides hợp nhất với Chani và người Fremen trên hành tinh cát Arrakis trong hành trình báo thù và đối mặt định mệnh của cả vũ trụ.",
            poster: "https://image.tmdb.org/t/p/w500/1pdfLvkbY9ohJlCjQH2CZjjYVvJ.jpg",
            backdrop: "https://image.tmdb.org/t/p/w1280/xOMo8BRK7PfcJv9JCnx7s5hj0PX.jpg",
            showtimes: [
                { time: "16:30", room: "Phòng 03", format: "2D", seatsLeft: 54 },
                { time: "19:45", room: "Phòng 03", format: "2D", seatsLeft: 34 },
                { time: "22:15", room: "Phòng 04", format: "2D Phụ đề", seatsLeft: 62 }
            ]
        },
        {
            id: "kfp4", category: "now", title: "Kung Fu Panda 4", englishTitle: "Kung Fu Panda 4",
            age: "P", ageClass: "age-p", format: "2D Laser", tags: ["2D"],
            duration: 94, releaseDate: "28/11/2026",
            genre: "Hoạt hình, Võ thuật", director: "Mike Mitchell",
            cast: "Jack Black, Awkwafina, Viola Davis",
            language: "Lồng tiếng & Phụ đề",
            room: "Phòng 02", seatsLeft: 65, totalSeats: 120,
            trailerId: "_inKs4eeHiI",
            synopsis: "Po được chọn trở thành Thủ lĩnh Tinh thần và phải tìm kiếm Thần Long Đại Hiệp kế nhiệm trước khi phù thủy Tắc Kè Bông triệu hồi tất cả phản diện cũ.",
            poster: "https://image.tmdb.org/t/p/w500/kDp1vUBnMpe8ak4rjgl3cLELqjU.jpg",
            backdrop: "https://image.tmdb.org/t/p/w1280/kDp1vUBnMpe8ak4rjgl3cLELqjU.jpg",
            showtimes: [
                { time: "15:00", room: "Phòng 02", format: "2D Lồng tiếng", seatsLeft: 80 },
                { time: "17:45", room: "Phòng 02", format: "2D Lồng tiếng", seatsLeft: 65 },
                { time: "20:00", room: "Phòng 02", format: "2D Phụ đề", seatsLeft: 71 }
            ]
        },
        {
            id: "wildrobot", category: "now", title: "Robot Hoang Dã", englishTitle: "The Wild Robot",
            age: "P", ageClass: "age-p", format: "2D / 3D Atmos", tags: ["2D", "3D"],
            duration: 102, releaseDate: "25/11/2026",
            genre: "Hoạt hình, Phiêu lưu", director: "Chris Sanders",
            cast: "Lupita Nyong'o, Pedro Pascal, Kit Connor",
            language: "Lồng tiếng & Phụ đề",
            room: "Phòng 04", seatsLeft: 26, totalSeats: 120,
            trailerId: "67vbA5ZJdKQ",
            synopsis: "Chuyến phiêu lưu đầy cảm xúc của chú robot Roz lạc trên hòn đảo hoang, học cách thích nghi với thiên nhiên và trở thành người mẹ bất đắc dĩ của một chú ngỗng con.",
            poster: "https://image.tmdb.org/t/p/w500/wTnV3PCVW5O92JMrFvvrRcV39RU.jpg",
            backdrop: "https://image.tmdb.org/t/p/w1280/wTnV3PCVW5O92JMrFvvrRcV39RU.jpg",
            showtimes: [
                { time: "18:15", room: "Phòng 04", format: "2D Phụ đề", seatsLeft: 26 },
                { time: "20:30", room: "Phòng 04", format: "2D Phụ đề", seatsLeft: 38 },
                { time: "22:30", room: "Phòng 04", format: "2D Phụ đề", seatsLeft: 52 }
            ]
        },
        {
            id: "gxk", category: "now", title: "Godzilla x Kong: Đế Chế Mới", englishTitle: "Godzilla x Kong",
            age: "C13", ageClass: "age-c13", format: "3D", tags: ["3D"],
            duration: 115, releaseDate: "22/11/2026",
            genre: "Hành động, Giả tưởng", director: "Adam Wingard",
            cast: "Rebecca Hall, Brian Tyree Henry, Dan Stevens",
            language: "Tiếng Anh - Phụ đề Việt",
            room: "Phòng 03", seatsLeft: 51, totalSeats: 140,
            trailerId: "lV1OOlGwExM",
            synopsis: "Kong và Godzilla buộc phải hợp sức đối đầu với một mối đe dọa khổng lồ chưa từng được biết đến ẩn sâu bên dưới Trái Đất Rỗng.",
            poster: "https://image.tmdb.org/t/p/w500/z1p34vh7dEOnLDmyCrlUVLuoDzd.jpg",
            backdrop: "https://image.tmdb.org/t/p/w1280/z1p34vh7dEOnLDmyCrlUVLuoDzd.jpg",
            showtimes: [
                { time: "15:45", room: "Phòng 05", format: "3D Atmos", seatsLeft: 66 },
                { time: "18:30", room: "Phòng 05", format: "3D Atmos", seatsLeft: 51 },
                { time: "21:30", room: "Phòng 03", format: "2D", seatsLeft: 42 }
            ]
        },
        {
            id: "exhuma", category: "now", title: "Exhuma: Quật Mộ Trùng Ma", englishTitle: "Exhuma",
            age: "C16", ageClass: "age-c16", format: "2D Atmos", tags: ["2D"],
            duration: 134, releaseDate: "20/11/2026",
            genre: "Kinh dị, Bí ẩn", director: "Jang Jae-hyun",
            cast: "Choi Min-sik, Kim Go-eun, Lee Do-hyun",
            language: "Tiếng Hàn - Phụ đề Việt",
            room: "Phòng 05", seatsLeft: 18, totalSeats: 100,
            trailerId: "4b6wT1t2wY4",
            synopsis: "Hai pháp sư trẻ cùng thầy phong thủy hợp tác thực hiện nghi lễ khai quật một ngôi mộ bí ẩn và vô tình đánh thức thế lực hắc ám ngàn năm.",
            poster: "https://image.tmdb.org/t/p/w500/pQYHouPsDw32FhDLr7E3jmw0WTk.jpg",
            backdrop: "https://image.tmdb.org/t/p/w1280/pQYHouPsDw32FhDLr7E3jmw0WTk.jpg",
            showtimes: [
                { time: "19:15", room: "Phòng 05", format: "2D Phụ đề", seatsLeft: 18 },
                { time: "21:45", room: "Phòng 05", format: "2D Phụ đề", seatsLeft: 24 },
                { time: "23:10", room: "Phòng 05", format: "2D Phụ đề", seatsLeft: 44 }
            ]
        },
        {
            id: "dp3", category: "upcoming", title: "Deadpool & Wolverine", englishTitle: "Deadpool & Wolverine",
            age: "C18", ageClass: "age-c18", format: "3D", tags: ["3D"],
            rating: "Sắp chiếu", duration: 127, releaseDate: "12/12/2026",
            genre: "Hành động, Hài hước", director: "Shawn Levy",
            cast: "Ryan Reynolds, Hugh Jackman",
            language: "Tiếng Anh - Phụ đề Việt",
            room: "Phòng 03", seatsLeft: 0, totalSeats: 140,
            trailerId: "73_1biulkYk",
            synopsis: "Wade Wilson hợp tác bất đắc dĩ cùng Wolverine trong một nhiệm vụ xuyên đa vũ trụ đầy kịch tính và hài hước.",
            poster: "https://image.tmdb.org/t/p/w500/8cdWjvZQUExUUTzyp4t6EDMubfO.jpg",
            backdrop: "https://image.tmdb.org/t/p/w1280/8cdWjvZQUExUUTzyp4t6EDMubfO.jpg",
            showtimes: []
        },
        {
            id: "io2", category: "upcoming", title: "Những Mảnh Ghép Cảm Xúc 2", englishTitle: "Inside Out 2",
            age: "P", ageClass: "age-p", format: "2D / 3D", tags: ["2D", "3D"],
            rating: "Sắp chiếu", duration: 96, releaseDate: "19/12/2026",
            genre: "Hoạt hình, Gia đình", director: "Kelsey Mann",
            cast: "Amy Poehler, Maya Hawke",
            language: "Lồng tiếng & Phụ đề",
            room: "Phòng 01", seatsLeft: 0, totalSeats: 140,
            trailerId: "LEjhY15eCx0",
            synopsis: "Trụ sở cảm xúc trong tâm trí Riley bước vào tuổi thiếu niên bất ngờ chào đón những cảm xúc mới đầy hỗn loạn.",
            poster: "https://image.tmdb.org/t/p/w500/vpnVM9B6NMmQpWeZvzLvDESb2QY.jpg",
            backdrop: "https://image.tmdb.org/t/p/w1280/vpnVM9B6NMmQpWeZvzLvDESb2QY.jpg",
            showtimes: []
        },
        {
            id: "glad2", category: "upcoming", title: "Võ Sĩ Giác Đấu II", englishTitle: "Gladiator II",
            age: "C18", ageClass: "age-c18", format: "2D", tags: ["2D"],
            rating: "Sắp chiếu", duration: 148, releaseDate: "25/12/2026",
            genre: "Sử thi, Hành động", director: "Ridley Scott",
            cast: "Paul Mescal, Pedro Pascal, Denzel Washington",
            language: "Tiếng Anh - Phụ đề Việt",
            room: "Phòng 03", seatsLeft: 0, totalSeats: 140,
            trailerId: "4rgYUipGJNo",
            synopsis: "Nhiều năm sau cái chết của Maximus, Lucius buộc phải bước vào đấu trường Colosseum để giành lại danh dự cho Rome.",
            poster: "https://image.tmdb.org/t/p/w500/2cxhvwyEwRlysAmRH4iodkvo0z5.jpg",
            backdrop: "https://image.tmdb.org/t/p/w1280/2cxhvwyEwRlysAmRH4iodkvo0z5.jpg",
            showtimes: []
        }
    ],

    dates: [
        { key: "04/12", dow: "Thứ 6", label: "Hôm nay · 04/12" },
        { key: "05/12", dow: "Thứ 7", label: "Ngày mai · 05/12" },
        { key: "06/12", dow: "Chủ Nhật", label: "Chủ Nhật · 06/12" },
        { key: "07/12", dow: "Thứ 2", label: "Thứ Hai · 07/12" },
        { key: "08/12", dow: "Thứ 3", label: "Thứ Ba · 08/12" }
    ],

    getMovie(id) {
        return this.movies.find(m => m.id === id) || this.movies[0];
    }
};

// ============================================================================
// I18N (FULL VI / EN LANGUAGE SWITCHER ACROSS ENTIRE SITE)
// ============================================================================
window.StorylineCinema = {
    name: "Storyline Cinema",

    setPageTitle(title) {
        document.querySelector("title").dataset.cinemaPageTitle = title;
        document.title = title ? `${title} - ${this.name}` : this.name;
        document.querySelector('meta[property="og:title"]')?.setAttribute("content", document.title);
    },

    async loadSettings() {
        try {
            const response = await fetch("/api/customer/settings", { cache: "no-store" });
            if (!response.ok) return;

            const settings = await response.json();
            const fields = {
                "cinema-hours": `${settings.opensAt} – ${settings.closesAt}`,
                "cinema-address": settings.address,
                "cinema-hotline": settings.hotline,
                "cinema-hold-minutes": settings.seatHoldMinutes,
                "cinema-refund-cutoff": settings.refundCutoffMinutes,
                "cinema-refund-fee": new Intl.NumberFormat("vi-VN", { style: "currency", currency: "VND" }).format(settings.fixedRefundFee)
            };
            Object.entries(fields).forEach(([field, value]) => {
                document.querySelectorAll(`[data-${field}]`).forEach(element => {
                    element.textContent = value;
                });
            });
            document.querySelectorAll("[data-cinema-hotline-link]").forEach(link => {
                link.href = `tel:${String(settings.hotline).replace(/[^\d+]/g, "")}`;
            });
            const name = typeof settings?.cinemaName === "string" ? settings.cinemaName.trim() : "";
            if (!name) return;

            this.name = name;
            document.querySelectorAll("[data-cinema-name]").forEach(element => {
                element.textContent = name;
            });
            this.setPageTitle(document.querySelector("title").dataset.cinemaPageTitle ?? "");
        } catch {
            // Keep the initial page content when the settings endpoint is unavailable.
        }
    }
};

window.StorylineI18n = {
    KEY: "storyline_lang",
    dict: {
        vi: {
            nav_home: "Trang Chủ", nav_movies: "Phim", nav_showtimes: "Lịch Chiếu",
            nav_pricing: "Giá Vé", nav_lookup: "Tra Cứu Vé",
            nav_login: "Đăng Nhập", nav_register: "Đăng Ký", nav_search: "Tìm phim...",
            dd_profile: "Tài Khoản Hội Viên", dd_tickets: "Vé Của Tôi", dd_rewards: "Đổi Điểm Thưởng", dd_logout: "Đăng Xuất",
            stage_badge: "SÂN KHẤU PHIM 3D NGÂN HÀ", stage_hint: "· Kéo chuột hoặc bấm poster để xoay 3D",
            flt_all_now: "Tất Cả Đang Chiếu", flt_anim: "Hoạt Hình", flt_action: "Hành Động / Viễn Tưởng",
            flt_horror: "Kinh Dị", flt_upcoming: "Sắp Chiếu", flt_all: "Tất cả",
            sec_movies: "DANH MỤC PHIM", sec_live: "SUẤT CHIẾU SẮP BẮT ĐẦU HÔM NAY",
            sec_promo: "ƯU ĐÃI HỘI VIÊN", sec_tech: "TRẢI NGHIỆM CÔNG NGHỆ RẠP STORYLINE",
            tab_now: "Đang Chiếu", tab_up: "Sắp Chiếu",
            btn_buy: "Mua Vé Ngay", btn_more: "Xem Thêm", btn_details: "Chi tiết",
            ticker_movies: "Phim Bom Tấn Đang Chiếu",
            ticker_qr: "Thanh Toán VietQR & Vé Điện Tử QR", ticker_points: "Đăng Ký Hội Viên Tặng Ngay 50 Điểm",
            cinema_hours_label: "Giờ mở cửa", cinema_hours_daily: "(hằng ngày, kể cả ngày lễ)",
            ft_otp_qr: "Xác thực tài khoản qua email OTP · Quét vé QR khi vào rạp.",
            faq_refund_intro: "Gửi yêu cầu hoàn vé tại mục", faq_refund_cutoff: "Số phút tối thiểu trước giờ chiếu",
            faq_refund_fee: "Phí xử lý mỗi vé",
            link_full_schedule: "Lịch chiếu đầy đủ", link_pricing: "Xem bảng giá",
            tech1_title: "Màn Hình Cong Khổ Lớn", tech1_desc: "Hình ảnh Laser sắc nét, độ tương phản sống động trên màn hình cong khổ lớn.",
            tech2_title: "Âm Thanh Dolby Atmos", tech2_desc: "Hệ thống âm thanh vòm 360° chân thực đến từng chi tiết.",
            tech3_title: "Ghế Đôi Sweetbox", tech3_desc: "Hàng ghế đôi riêng tư, êm ái dành cho các cặp đôi và gia đình.",
            tech4_title: "Vào Rạp Bằng Mã QR", tech4_desc: "Không cần in vé giấy — mở mã QR trên điện thoại và quét trực tiếp tại cửa phòng chiếu.",
            ft_movies_col: "Phim & Lịch", ft_account_col: "Tài Khoản & Vé", ft_policy_col: "Chính Sách Rạp",
            ft_now: "Phim Đang Chiếu", ft_up: "Phim Sắp Chiếu", ft_sch: "Lịch Chiếu Theo Ngày", ft_price: "Bảng Giá Vé",
            ft_lookup: "Tra Cứu Mã Vé", ft_login: "Đăng Nhập Hội Viên", ft_reg: "Đăng Ký Thành Viên", ft_pts: "Quản Lý Điểm Thưởng",
            ft_p1: "Thanh toán VietQR tự động xác nhận", ft_p2: "Vào rạp nhanh bằng mã QR điện tử", ft_p3: "Hoàn / hủy vé trước giờ chiếu",
            ft_copy: "Cổng đặt vé trực tuyến dành cho khách hàng.",
            login_title: "Đăng Nhập", login_sub: "Dành cho khách hàng & hội viên Storyline Cinema",
            login_or: "hoặc tiếp tục với", login_no_acc: "Chưa có tài khoản?",
            reg_title: "Đăng Ký Hội Viên", reg_sub: "Nhập thông tin cá nhân để tạo tài khoản Storyline Cinema",
            reg_btn: "Tạo Tài Khoản & Nhận 50 Điểm", reg_or: "hoặc đăng ký nhanh với", reg_has_acc: "Đã có tài khoản?",
            bk_step1: "1. Chọn Ghế", bk_step2: "2. Bắp Nước", bk_step3: "3. Thanh Toán", bk_step4: "4. Vé Điện Tử",
            bk_hold: "Thời gian giữ ghế:", bk_screen: "MÀN HÌNH CHIẾU", bk_total: "Tổng cộng",
            sch_title: "Lịch Chiếu Tại", price_title: "Bảng Giá Vé, Bắp Nước & Ưu Đãi", lookup_title: "Tra Cứu Vé Điện Tử",
            sup_title: "Trung Tâm Hỗ Trợ & Chỉ Đường Đến Rạp", sup_faq: "Câu Hỏi Thường Gặp (FAQ)",
            news_title: "Góc Điện Ảnh & Sự Kiện Rạp", cta_book: "Đặt Vé"
        },
        en: {
            nav_home: "Home", nav_movies: "Movies", nav_showtimes: "Showtimes",
            nav_pricing: "Pricing", nav_lookup: "Ticket Lookup",
            nav_login: "Sign In", nav_register: "Sign Up", nav_search: "Search movies...",
            dd_profile: "Member Account", dd_tickets: "My Tickets", dd_rewards: "Redeem Points", dd_logout: "Sign Out",
            stage_badge: "3D GALAXY FILM STAGE", stage_hint: "· Drag or click any poster to spin in 3D",
            flt_all_now: "All Now Showing", flt_anim: "Animation", flt_action: "Action / Sci-Fi",
            flt_horror: "Horror", flt_upcoming: "Coming Soon", flt_all: "All",
            sec_movies: "MOVIE CATALOG", sec_live: "STARTING SOON TODAY",
            sec_promo: "MEMBER OFFERS", sec_tech: "STORYLINE CINEMA EXPERIENCE",
            tab_now: "Now Showing", tab_up: "Coming Soon",
            btn_buy: "Book Tickets", btn_more: "View All", btn_details: "Details",
            ticker_movies: "Blockbusters Now Showing",
            ticker_qr: "VietQR Payments & QR E-Tickets", ticker_points: "Earn 50 Points When You Join",
            cinema_hours_label: "Opening hours", cinema_hours_daily: "(daily, including public holidays)",
            ft_otp_qr: "Verify your account by email and scan your e-ticket at the entrance.",
            faq_refund_intro: "Request a refund under", faq_refund_cutoff: "Minimum minutes before showtime",
            faq_refund_fee: "Processing fee per ticket",
            link_full_schedule: "Full schedule", link_pricing: "View pricing",
            tech1_title: "Giant Curved Screen", tech1_desc: "Ultra-sharp Laser projection with vivid contrast on a giant curved screen.",
            tech2_title: "Dolby Atmos 7.1", tech2_desc: "Immersive 360° surround sound bringing every cinematic detail to life.",
            tech3_title: "Sweetbox Couple Seats", tech3_desc: "Cozy private double seating designed for couples and families.",
            tech4_title: "Fast-Track QR Check-in", tech4_desc: "Paperless entry — scan your e-ticket QR code at the gate in 3 seconds.",
            ft_movies_col: "Movies & Schedule", ft_account_col: "Account & Tickets", ft_policy_col: "Cinema Policies",
            ft_now: "Now Showing", ft_up: "Coming Soon", ft_sch: "Daily Showtimes", ft_price: "Ticket Pricing",
            ft_lookup: "Ticket Lookup", ft_login: "Member Sign In", ft_reg: "Join Membership", ft_pts: "Manage Rewards",
            ft_p1: "Instant VietQR payment verification", ft_p2: "Fast-Track entry via QR e-ticket", ft_p3: "Online refund requests before showtime",
            ft_copy: "Online customer ticket booking portal.",
            login_title: "Sign In", login_sub: "For Storyline Cinema guests & members",
            login_or: "or continue with", login_no_acc: "Don't have an account?",
            reg_title: "Join Membership", reg_sub: "Create your Storyline Cinema member account",
            reg_btn: "Create Account & Get 50 Points", reg_or: "or sign up with", reg_has_acc: "Already have an account?",
            bk_step1: "1. Select Seats", bk_step2: "2. Concessions", bk_step3: "3. Payment", bk_step4: "4. E-Ticket",
            bk_hold: "Seat hold timer:", bk_screen: "CINEMA SCREEN", bk_total: "Total",
            sch_title: "Daily Showtimes at", price_title: "Ticket Pricing, Combos & Offers", lookup_title: "E-Ticket Lookup",
            sup_title: "Support Center & Cinema Directions", sup_faq: "Frequently Asked Questions (FAQ)",
            news_title: "Cinema News & Movie Reviews", cta_book: "Book Now"
        }
    },
    getLang() { return localStorage.getItem(this.KEY) || "vi"; },
    t(key) {
        const lang = this.getLang();
        return (this.dict[lang] && this.dict[lang][key]) || this.dict.vi[key] || key;
    },
    _origText: new WeakMap(),
    _origPlaceholder: new WeakMap(),
    _observer: null,
    _obsTimer: null,
    viToEnPhrases: {
        "Ưu Đãi": "Offers",
        "Phim Đang Chiếu": "Now Showing",
        "Phim Sắp Chiếu": "Coming Soon",
        "Góc Điện Ảnh & Review": "Cinema News & Reviews",
        "Góc Điện Ảnh & Sự Kiện": "Cinema News & Events",
        "Chương Trình Ưu Đãi": "Promotions & Offers",
        "Tra Cứu Mã Vé & QR": "Ticket Lookup & QR",
        "Thẻ Thành Viên & Tích Điểm": "Membership & Points",
        "Danh Sách Phim Yêu Thích": "Favorite Movies",
        "Phim Yêu Thích": "Favorite Movies",
        "Câu Hỏi Thường Gặp (FAQ)": "Frequently Asked Questions (FAQ)",
        "Bản Đồ & Chỉ Đường Rạp": "Cinema Map & Directions",
        "Thanh Toán & Bảo Mật": "Payment & Security",
        "Điều khoản sử dụng": "Terms of Use",
        "Chính sách bảo mật": "Privacy Policy",
        "Hỗ trợ & FAQ": "Support & FAQ",
        "Trang Chủ": "Home",
        "Phim": "Movies",
        "Lịch Chiếu": "Showtimes",
        "Giá Vé": "Pricing",
        "Tra Cứu Vé": "Ticket Lookup",
        "Đăng Nhập": "Sign In",
        "Đăng Ký": "Sign Up",
        "Đăng Ký Hội Viên": "Member Sign Up",
        "Đăng ký ngay": "Sign up now",
        "Đăng nhập": "Sign in",
        "Đăng Xuất": "Sign Out",
        "Số điện thoại hoặc Email": "Phone number or Email",
        "Mật khẩu": "Password",
        "Quên mật khẩu?": "Forgot password?",
        "Ghi nhớ đăng nhập": "Remember me",
        "hoặc tiếp tục với": "or continue with",
        "hoặc đăng ký nhanh với": "or sign up with",
        "Chưa có tài khoản?": "Don't have an account?",
        "Đã có tài khoản?": "Already have an account?",
        "Họ và tên": "Full Name",
        "Số điện thoại": "Phone Number",
        "Email nhận vé điện tử & mã OTP": "Email for E-Ticket & OTP",
        "Email nhận vé điện tử": "Email for E-Ticket",
        "Mã OTP xác thực Email (6 chữ số)": "Email Verification OTP (6 digits)",
        "Mã OTP (6 chữ số)": "OTP Code (6 digits)",
        "Gửi OTP": "Send OTP",
        "Gửi lại OTP": "Resend OTP",
        "Nhập lại mật khẩu": "Confirm Password",
        "Mật khẩu mới": "New Password",
        "Tôi đồng ý với điều khoản thành viên Storyline Cinema": "I agree to the Storyline Cinema membership terms",
        "Tạo Tài Khoản & Nhận 50 Điểm": "Create Account & Get 50 Points",
        "Khôi Phục Mật Khẩu": "Reset Password",
        "Xác thực mã OTP 6 số gửi qua Email đã đăng ký": "Verify the 6-digit OTP sent to your registered email",
        "Email tài khoản": "Account Email",
        "Đặt Lại Mật Khẩu": "Reset Password",
        "MIỄN PHÍ TRỌN ĐỜI": "FREE FOR LIFE",
        "Đặt vé nhanh hơn, tích điểm thưởng cho mỗi suất chiếu.": "Book faster and earn loyalty points on every showtime.",
        "Đăng ký hội viên, nhận ngay 50 điểm chào mừng.": "Join membership and get 50 welcome points instantly.",
        "Mỗi 1.000đ tiền vé được 1 điểm": "Earn 1 point per VND 1,000 of tickets",
        "Quản lý vé điện tử QR & lịch sử giao dịch": "Manage QR e-tickets & booking history",
        "Đổi điểm lấy vé 2D, combo & voucher": "Redeem points for 2D tickets, combos & vouchers",
        "Tạo thẻ thành viên điện tử chỉ trong 30 giây": "Create your digital membership card in 30 seconds",
        "Hỗ trợ hoàn / hủy vé trực tuyến trước giờ chiếu": "Online refund requests before showtime, minimum",
        "phút": "minutes",
        "Tất cả": "All",
        "Mọi thể loại": "All Genres",
        "Mặc định": "Default",
        "Điểm cao nhất": "Highest Rated",
        "Thời lượng dài nhất": "Longest Duration",
        "Mọi khung giờ": "All Time Slots",
        "Sáng (trước 12:00)": "Morning (before 12:00)",
        "Chiều (12:00 – 18:00)": "Afternoon (12:00 – 18:00)",
        "Tối (sau 18:00)": "Evening (after 18:00)",
        "Mua Vé Ngay": "Book Tickets",
        "Xem Chi Tiết": "View Details",
        "Chi Tiết": "Details",
        "Đặt Vé": "Book Now",
        "Đặt Vé Trải Nghiệm Ngay": "Book Experience Now",
        "Trailer HD": "HD Trailer",
        "Trước": "Prev",
        "Sau": "Next",
        "Hôm nay": "Today",
        "Ngày mai": "Tomorrow",
        "Chọn ghế (tối đa 8 ghế)": "Select seats (max 8)",
        "Vào 3D 360° khi bấm ghế": "Enter 3D 360° on seat click",
        "Gợi ý ghế đẹp:": "Smart pick:",
        "2 ghế": "2 seats",
        "4 ghế": "4 seats",
        "Góc Nhìn 3D 360°": "3D 360° View",
        "Phòng Chiếu 3D: BẬT": "3D Hall: ON",
        "Phòng Chiếu 2D: PHẲNG": "2D Hall: FLAT",
        "Tiếp Tục: Bắp Nước": "Continue: Concessions",
        "Tiếp Tục: Thanh Toán": "Continue: Payment",
        "Xác Nhận Thanh Toán": "Confirm Payment",
        "Quay lại": "Back",
        "Tổng cộng": "Total",
        "Chưa chọn": "None",
        "Lưu Ảnh Vé (.PNG)": "Download Ticket (.PNG)",
        "Mua Thêm Bắp Nước": "Add Concessions",
        "In Vé": "Print Ticket",
        "In Hóa Đơn": "Print Invoice",
        "Yêu Cầu Hoàn Vé": "Request Refund",
        "Hóa Đơn": "Invoice",
        "Xem QR": "View QR",
        "Kho Quà Đổi Điểm": "Rewards Catalog",
        "Cập Nhật Thông Tin Cá Nhân": "Update Personal Info",
        "Lưu Thay Đổi": "Save Changes",
        "Mật khẩu hiện tại": "Current password",
        "Mã gửi tới email mới": "Code sent to the new email",
        "Mã gửi tới email hiện tại": "Code sent to the current email",
        "Gửi mã": "Send code",
        "Xác nhận chủ tài khoản": "Confirm it's you",
        "Nhận mã qua email hiện tại": "Get a code by current email",
        "Dùng mật khẩu hiện tại": "Use current password",
        "Tài khoản đang hoạt động": "Account active",
        "Hồ sơ hội viên đang ngừng, liên hệ rạp để mở lại.": "Your membership is suspended. Contact the cinema to reopen it.",
        "Còn một bước nữa": "One more step",
        "Hoàn Tất": "Finish",
        "Trợ Lý Storyline Cinema": "Storyline Cinema Assistant",
        "Gợi ý phim · Giá vé · Chính sách rạp": "Movie tips · Pricing · Policies",
        "Phim gì hay?": "Top movies?",
        "Phim gia đình": "Family movies",
        "Phim 3D": "3D movies",
        "Hoàn vé": "Refunds",
        "Mở Google Maps": "Open Google Maps",
        "Xem Lịch Chiếu": "View Showtimes",
        "Bảng Giá Vé & Bắp Nước": "Ticket & Combo Pricing",
        "Dashboard Hội Viên": "Member Dashboard",
        "Tổng Quan": "Overview",
        "Vé Của Tôi": "My Tickets",
        "Đổi Điểm & Lịch Sử": "Rewards & History",
        "Cập Nhật Hồ Sơ": "Profile Settings",
        "Đặt Vé Nhanh": "Quick Booking",
        "Tổng Chi Tiêu": "Total Spent",
        "Vé Đã Đặt": "Tickets Booked",
        "Điểm Khả Dụng": "Available Points",
        "Combo & Yêu Thích": "Combos & Favorites",
        "Thẻ Thành Viên Điện Tử": "Digital Membership Card",
        "Đưa mã QR tại quầy POS để tích điểm trực tiếp": "Show this QR code at the POS counter to earn points",
        "Tiến trình lên hạng Gold": "Progress to Gold Tier",
        "Tiến trình lên hạng Diamond": "Progress to Diamond Tier",
        "Đã đạt hạng cao nhất Diamond": "Highest Tier Achieved: Diamond",
        "Quyền lợi tích điểm hiện tại": "Current earn rate",
        "Suất Chiếu Sắp Tới": "Upcoming Showtime",
        "Xem tất cả vé →": "View all tickets →",
        "Chi Tiêu 6 Tháng Gần Nhất": "Last 6 Months Spending",
        "Đơn vị: VNĐ": "Unit: VND",
        "Biến Động Điểm Gần Đây": "Recent Points Activity",
        "Xem lịch sử →": "View history →",
        "Vé Đã Đặt Của Tôi": "My Booked Tickets",
        "Quản lý vé điện tử, xuất hóa đơn PNG và tra cứu hoàn vé": "Manage e-tickets, download PNG invoices & request refunds",
        "Đặt Thêm Vé": "Book More Tickets",
        "Khám Phá Phim": "Explore Movies",
        "Lịch Sử Tích & Đổi Điểm": "Points & Redemption History",
        "Thời gian": "Date & Time",
        "Loại": "Type",
        "Nội dung giao dịch": "Description",
        "Điểm": "Points",
        "Tích điểm": "Earned",
        "Đổi quà": "Redeemed",
        "Thưởng": "Bonus",
        "Thông tin được đồng bộ trực tiếp với hệ thống hội viên Storyline Cinema": "Synced directly with Storyline Cinema membership database",
        "Tài khoản đang hoạt động": "Account Active",
        "Email nhận vé & OTP": "Email for Tickets & OTP",
        "Đổi mật khẩu mới (để trống nếu giữ nguyên)": "New Password (leave blank to keep current)",
        "Nhập lại mật khẩu mới": "Confirm New Password",
        "Đăng Ký Hội Viên Miễn Phí": "Join Membership Free",
        "Đặt Vé Ngay": "Book Tickets Now",
        "Chương Trình Ưu Đãi Đang Áp Dụng": "Active Promotions & Offers",
        "Quy Định Phân Loại Độ Tuổi": "Age Rating Policy",
        "Hạng Hội Viên & Chính Sách Hoàn Vé": "Membership Tiers & Refund Policy",
        "Menu Combo Bắp Nước & Đồ Ăn Nhẹ": "Concession Combos & Snacks Menu",
        "1. Thông tin": "1. Info",
        "2. Xác thực OTP": "2. Verify OTP",
        "1. Email": "1. Email",
        "2. Mã OTP": "2. OTP Code",
        "3. Mật khẩu mới": "3. New Password",
        "Tiếp Tục & Nhận Mã OTP": "Continue & Get OTP",
        "Tiếp Tục & Gửi Mã OTP": "Continue & Send OTP",
        "Xác Thực OTP": "Verify OTP",
        "Lưu Mật Khẩu Mới": "Save New Password",
        "Quay lại sửa thông tin": "Back to edit info",
        "Đổi địa chỉ Email": "Change Email",
        "Gửi lại mã OTP": "Resend OTP",
        "Chưa nhận được mã?": "Didn't receive code?",
        "Điều Khoản Sử Dụng": "Terms of Use",
        "Chính Sách Bảo Mật": "Privacy Policy",
        "ĐANG CHIẾU HOT": "NOW SHOWING HOT",
        "Xem Trailer HD": "Watch HD Trailer",
        "Kéo hoặc bấm poster để đổi phim": "Drag or click poster to switch movie",
        "Ưu đãi của tôi": "My Offers",
        "Không hết hạn": "No expiry",
        "Món đang tạm ngừng bán": "Currently unavailable",
        "Bạn chưa có suất chiếu sắp tới nào.": "You have no upcoming showtimes yet.",
        "Chọn suất chiếu ngay →": "Choose a showtime now →",
        "Mọi khung giờ": "All time slots",
        "Hỗ Trợ & Bản Đồ Rạp": "Support & Cinema Map",
        "Giải đáp nhanh quy định rạp, hướng dẫn đặt/hoàn vé và bản đồ chỉ đường trực tiếp tới Storyline Cinema.": "Quick answers to cinema policies, booking/refund guides, and direct directions to Storyline Cinema.",
        "Địa chỉ cụm rạp": "Cinema Address",
        "Giờ mở cửa": "Opening Hours",
        "Bãi giữ xe": "Parking",
        "Hầm gửi xe máy & ô tô rộng rãi (miễn phí 3 giờ đầu khi có mã vé QR)": "Spacious motorbike & car basement parking (first 3 hours free with QR ticket)",
        "Hotline CSKH": "Customer Care Hotline",
        "1. Chính sách hoàn / hủy vé trực tuyến như thế nào?": "1. What is the online ticket refund / cancellation policy?",
        "2. Đặt vé xong tôi có cần in vé giấy không?": "2. Do I need to print a paper ticket after booking?",
        "3. Quy định độ tuổi C13, C16, C18?": "3. What are the C13, C16, C18 age ratings?",
        "4. Đã mua vé rồi có mua thêm Combo Bắp Nước được không?": "4. Can I add Popcorn & Drink combos after booking my ticket?",
        "5. Vì sao hệ thống không cho để trống 1 ghế lẻ?": "5. Why does the system prevent leaving a single empty seat gap?",
        "Hỗ Trợ / Đặt Vé Nhóm": "Support / Group Booking",
        "Gọi Hotline": "Call Hotline",
        "Chưa có đánh giá": "No reviews yet",
        "Chưa mở bán": "Not on sale yet",
        "Đã ngừng chiếu": "No longer showing",
        "Đã qua giờ chiếu": "Showtime has passed",
        "Đã hết giờ vào rạp": "Admission has closed",
        "Hiện chưa bán bắp nước": "Concessions are not on sale right now",
        "An Toàn & Bảo Mật Giao Dịch": "Safe & Secure Transactions",
        "Tại Quầy POS": "At Box Office",
        "Ưu Đãi, Voucher & Đặc Quyền Hội Viên": "Offers, Vouchers & Member Perks",
        "Ưu Đãi & Khuyến Mãi": "Offers & Promotions",
        "Xem Bảng Giá Vé": "View Ticket Pricing",
        "Mã Giảm Giá Đang Mở Áp Dụng": "Active Promo Codes",
        "Sao chép": "Copy",
        "Xem Ưu Đãi & Voucher": "View Offers & Vouchers",
        "Gửi Đánh Giá": "Submit Review",
        "Chưa có đánh giá nào cho bộ phim này. Hãy là người đầu tiên chia sẻ cảm nhận!": "No reviews for this movie yet. Be the first to share your thoughts!",
        "Không cần! Bạn chỉ cần mở mã QR điện tử (hoặc file ảnh": "No need! Just open your digital QR code (or saved",
        "đã lưu về điện thoại) và quét trực tiếp tại cổng soát vé Fast-Track trong 3 giây.": "image on your phone) and scan directly at the Fast-Track gate in 3 seconds.",
        "Hoàn toàn được! Bạn chỉ cần vào trang": "Absolutely! Just visit the",
        "nhập mã vé và bấm": "enter your ticket code and click",
        "— combo sẽ được gộp chung vào cùng mã QR hiện tại của bạn.": "— your combos will be merged into your existing ticket QR code.",
        "Bảng Giá Vé & Bắp Nước": "Ticket & Combo Pricing",
        "Giá Vé Theo Định Dạng Phòng Chiếu": "Ticket Pricing by Screen Format",
        "Menu Bắp Nước & Combo F&B": "Concession Combos & Snacks Menu",
        "Lưu Ý Đặt Vé & Hoàn Vé": "Booking & Refund Notes",
        "Khám Phá Ưu Đãi & Voucher →": "Explore Offers & Vouchers →"
    },
    _translateText(viText) {
        const trimmed = viText.trim();
        if (!trimmed) return viText;
        if (this.viToEnPhrases[trimmed]) {
            return viText.replace(trimmed, this.viToEnPhrases[trimmed]);
        }
        // Handle common dynamic patterns
        let out = viText;
        if (/^Hạng\s+(Silver|Gold|Diamond)\s*·/.test(trimmed)) return trimmed.replace("Hạng", "Tier");
        if (/^[\d.]+\s*\/\s*[\d.]+\s+điểm hạng$/.test(trimmed)) return trimmed.replace("điểm hạng", "tier pts");
        if (/^Còn\s+[\d.]+\s+điểm hạng nữa để thăng hạng/.test(trimmed)) {
            return trimmed.replace("Còn", "Need").replace("điểm hạng nữa để thăng hạng", "more tier pts to reach");
        }
        if (/^Xem Thẻ Hội Viên & Đổi Điểm/.test(trimmed)) {
            return trimmed.replace("Xem Thẻ Hội Viên & Đổi Điểm", "View Member Card & Redeem").replace("điểm", "pts");
        }
        if (/^(\d+)\s+suất$/.test(trimmed)) return trimmed.replace(/^(\d+)\s+suất$/, (_, n) => `${n} ${Number(n) === 1 ? "show" : "shows"}`);
        if (/^(\d+)\s+vé$/.test(trimmed)) return trimmed.replace(/^(\d+)\s+vé$/, (_, n) => `${n} ${Number(n) === 1 ? "ticket" : "tickets"}`);
        if (/^(\d+)\s+combo$/.test(trimmed)) return trimmed.replace(/^(\d+)\s+combo$/, (_, n) => `${n} ${Number(n) === 1 ? "combo" : "combos"}`);
        if (/^(\d+)\s+đơn đã thanh toán$/.test(trimmed)) return trimmed.replace(/^(\d+)\s+đơn đã thanh toán$/, (_, n) => `${n} ${Number(n) === 1 ? "paid order" : "paid orders"}`);
        if (/^(\d+)\s+suất sắp chiếu$/.test(trimmed)) return trimmed.replace(/^(\d+)\s+suất sắp chiếu$/, (_, n) => `${n} ${Number(n) === 1 ? "upcoming show" : "upcoming shows"}`);
        if (/^(\d+)\s+phim đã lưu$/.test(trimmed)) return trimmed.replace(/^(\d+)\s+phim đã lưu$/, (_, n) => `${n} ${Number(n) === 1 ? "saved movie" : "saved movies"}`);
        if (trimmed === "all") return "All";
        if (trimmed === "Mọi khung giờ") return "All Time Slots";
        if (trimmed === "Sáng (trước 12:00)") return "Morning (before 12:00)";
        if (trimmed === "Chiều (12:00 - 17:59)") return "Afternoon (12:00 - 17:59)";
        if (trimmed === "Tối (từ 18:00)") return "Evening (from 18:00)";
        if (trimmed === "Không có suất chiếu phù hợp trong ngày này.") return "No matching showtimes available on this date.";
        if (trimmed === "Combo Bắp Nước mua online giảm đến 20%") return "Online Popcorn & Drink Combos Up to 20% Off";
        if (/^Thiếu\s+[\d.]+\s+điểm$/.test(trimmed)) return trimmed.replace("Thiếu", "Need").replace("điểm", "more pts");
        if (/^Tất cả\s*\(\d+\)$/.test(trimmed)) return trimmed.replace("Tất cả", "All");
        if (/^Hợp lệ\s*\(\d+\)$/.test(trimmed)) return trimmed.replace("Hợp lệ", "Valid");
        if (/^Đã vào rạp\s*\(\d+\)$/.test(trimmed)) return trimmed.replace("Đã vào rạp", "Checked in");
        if (/^Đã qua giờ chiếu\s*\(\d+\)$/.test(trimmed)) return trimmed.replace("Đã qua giờ chiếu", "Past");
        if (/^Đã hết giờ vào rạp\s*\(\d+\)$/.test(trimmed)) return trimmed.replace("Đã hết giờ vào rạp", "Admission closed");
        if (/^\d+\/\d+ vé đã vào/.test(trimmed)) return trimmed.replace("vé đã vào", "tickets checked in").replace("Đã qua giờ chiếu", "Showtime has passed").replace("Đã hết giờ vào rạp", "Admission has closed");
        if (/^Chờ hoàn\s*\(\d+\)$/.test(trimmed)) return trimmed.replace("Chờ hoàn", "Pending refund");
        if (/^Đã hủy\s*\(\d+\)$/.test(trimmed)) return trimmed.replace("Đã hủy", "Cancelled");
        if (/^Tham gia:\s*/.test(trimmed)) return trimmed.replace("Tham gia:", "Joined:");
        if (/^Còn\s+\d+\/\d+\s+ghế$/.test(trimmed)) return trimmed.replace("Còn", "Left:").replace("ghế", "seats");
        if (/^Còn\s+\d+\s+ghế$/.test(trimmed)) return trimmed.replace("Còn", "Left:").replace("ghế", "seats");
        if (/^Trang\s+\d+\s*\/\s*\d+$/.test(trimmed)) return trimmed.replace("Trang", "Page");
        if (/^Tìm thấy\s+[\d.,]+\s+phim/.test(trimmed)) {
            return trimmed
                .replace("Tìm thấy", "Found")
                .replace("phim đang chiếu", "now showing movies")
                .replace("phim sắp chiếu", "upcoming movies");
        }
        if (/^[+-]?[\d.]+\s+điểm$/.test(trimmed)) return trimmed.replace("điểm", "pts");
        if (/^Đổi\s+[\d.]+\s+điểm$/.test(trimmed)) return trimmed.replace("Đổi", "Redeem").replace("điểm", "pts");
        return out;
    },
    _applyTree(lang) {
        const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT, {
            acceptNode(node) {
                const p = node.parentElement;
                if (!p) return NodeFilter.FILTER_REJECT;
                const tag = p.tagName;
                if (tag === "SCRIPT" || tag === "STYLE" || tag === "NOSCRIPT" || tag === "CODE" || p.closest("[data-i18n]")) {
                    return NodeFilter.FILTER_REJECT;
                }
                return node.nodeValue && node.nodeValue.trim() ? NodeFilter.FILTER_ACCEPT : NodeFilter.FILTER_REJECT;
            }
        });
        let n;
        while ((n = walker.nextNode())) {
            if (!this._origText.has(n)) this._origText.set(n, n.nodeValue);
            const orig = this._origText.get(n);
            n.nodeValue = lang === "en" ? this._translateText(orig) : orig;
        }
        document.querySelectorAll("input[placeholder], textarea[placeholder]").forEach(el => {
            if (el.hasAttribute("data-i18n-placeholder")) return;
            if (!this._origPlaceholder.has(el)) this._origPlaceholder.set(el, el.placeholder);
            const orig = this._origPlaceholder.get(el);
            const map = {
                "Tìm tên phim...": "Search movie title...",
                "Tìm phim...": "Search movies...",
                "Hỏi về phim, giá vé, combo...": "Ask about movies, pricing, combos...",
                "0912345678 hoặc email@domain.com": "Phone number or email@domain.com",
                "Nhập mật khẩu": "Enter password",
                "Nhập 6 số OTP": "Enter 6-digit OTP",
                "Nhập 6 số OTP nhận được": "Enter the 6-digit OTP",
                "≥ 6 ký tự": "≥ 6 characters",
                "Xác nhận": "Confirm",
                "Tìm theo tên phim, mã vé, ghế...": "Search by movie, ticket code, seat...",
                "Tối thiểu 6 ký tự": "Minimum 6 characters",
                "Xác nhận mật khẩu mới": "Confirm new password",
                "Chia sẻ cảm nhận của bạn về bộ phim...": "Share your thoughts about this movie..."
            };
            el.placeholder = lang === "en" ? (map[orig] || orig) : orig;
        });
    },
    _ensureObserver() {
        if (this._observer) return;
        this._observer = new MutationObserver(() => {
            if (this.getLang() !== "en") return;
            clearTimeout(this._obsTimer);
            this._obsTimer = setTimeout(() => this._applyTree("en"), 60);
        });
        this._observer.observe(document.body, { childList: true, subtree: true });
    },
    init() {
        this._ensureObserver();
        this.apply(this.getLang(), false);
    },
    apply(lang, notify = true) {
        localStorage.setItem(this.KEY, lang);
        document.documentElement.lang = lang;
        const d = this.dict[lang] || this.dict.vi;
        document.querySelectorAll("[data-i18n]").forEach(el => {
            const key = el.getAttribute("data-i18n");
            if (!d[key]) return;
            if (el.children.length === 0) {
                el.textContent = d[key];
            } else {
                const textNode = Array.from(el.childNodes).find(n => n.nodeType === Node.TEXT_NODE && n.nodeValue.trim().length > 0);
                if (textNode) {
                    const leading = textNode.nodeValue.startsWith(" ") ? " " : "";
                    textNode.nodeValue = leading + d[key];
                } else {
                    el.appendChild(document.createTextNode(" " + d[key]));
                }
            }
        });
        document.querySelectorAll("[data-i18n-placeholder]").forEach(el => {
            const key = el.getAttribute("data-i18n-placeholder");
            if (d[key]) el.placeholder = d[key];
        });
        this._applyTree(lang);
        const lbl = document.getElementById("langToggleLabel");
        if (lbl) lbl.textContent = lang.toUpperCase();
        window.dispatchEvent(new CustomEvent("storyline:lang-changed", { detail: lang }));
        if (notify) {
            window.StorylineToast.show(lang === "en" ? "Switched language to English" : "Đã chuyển ngôn ngữ sang Tiếng Việt", "info");
        }
    },
    toggle() {
        const next = this.getLang() === "vi" ? "en" : "vi";
        this.apply(next, true);
    }
};

// ============================================================================
// TOAST NOTIFICATION SYSTEM (THAY CHO ALERT THÔ)
// ============================================================================
window.StorylineToast = {
    show(message, type = "info") {
        let wrap = document.getElementById("storylineToastWrap");
        if (!wrap) {
            wrap = document.createElement("div");
            wrap.id = "storylineToastWrap";
            wrap.className = "toast-wrap";
            document.body.appendChild(wrap);
        }
        const icon = type === "success" ? "bi-check-circle-fill text-success"
            : type === "error" ? "bi-exclamation-circle-fill text-danger"
            : "bi-stars text-brand";
        const el = document.createElement("div");
        el.className = "cinema-toast";
        el.innerHTML = `<i class="bi ${icon}"></i><span>${message}</span>`;
        wrap.appendChild(el);
        setTimeout(() => { el.classList.add("hide"); setTimeout(() => el.remove(), 300); }, 3200);
    }
};

// ============================================================================
// THEME MANAGER (LIGHT / DARK)
// ============================================================================
window.StorylineTheme = {
    KEY: "storyline_theme",
    init() { this.apply(localStorage.getItem(this.KEY) || "light"); },
    apply(theme) {
        document.documentElement.setAttribute("data-theme", theme);
        localStorage.setItem(this.KEY, theme);
        const icon = document.getElementById("themeToggleIcon");
        if (icon) icon.className = theme === "dark" ? "bi bi-sun-fill" : "bi bi-moon-stars-fill";
    },
    toggle() {
        const cur = document.documentElement.getAttribute("data-theme") || "light";
        const btn = document.getElementById("btnThemeToggle");
        if (btn) { btn.classList.remove("theme-spin"); void btn.offsetWidth; btn.classList.add("theme-spin"); }
        this.apply(cur === "dark" ? "light" : "dark");
    }
};

// ============================================================================
// AUTH, TICKETS, REVIEWS & FAVORITES STORE
// ============================================================================
window.StorylineAuth = {
    KEY: "storyline_member_demo",
    FAV_KEY: "storyline_fav_movies",

    getUser() { try { const r = localStorage.getItem(this.KEY); return r ? JSON.parse(r) : null; } catch { return null; } },
    login(user) { localStorage.setItem(this.KEY, JSON.stringify(user)); this.syncNavbar(); window.dispatchEvent(new CustomEvent("storyline:auth-changed", { detail: user })); },
    logout() { localStorage.removeItem(this.KEY); this.syncNavbar(); window.dispatchEvent(new CustomEvent("storyline:auth-changed", { detail: null })); },

    getFavorites() { try { return JSON.parse(localStorage.getItem(this.FAV_KEY) || "[]"); } catch { return []; } },
    toggleFavorite(movieId, title) {
        let favs = this.getFavorites();
        const exists = favs.includes(movieId);
        favs = exists ? favs.filter(x => x !== movieId) : [...favs, movieId];
        localStorage.setItem(this.FAV_KEY, JSON.stringify(favs));
        window.StorylineToast.show(exists ? `Đã bỏ "${title}" khỏi yêu thích` : `Đã lưu "${title}" vào danh sách yêu thích`, exists ? "info" : "success");
        return !exists;
    },

    // Đăng nhập xong quay lại đúng trang đang xem. Chỉ nhận đường dẫn trong web, không nhận trang tài khoản.
    nextUrl(fallback = "/Account/Profile") {
        const next = new URLSearchParams(window.location.search).get("next") || "";
        try {
            const url = new URL(next, window.location.origin);
            if (next.startsWith("/") && url.origin === window.location.origin && !/^\/(account\/(login|register)|auth\/)/i.test(url.pathname))
                return url.pathname + url.search + url.hash;
        } catch {}
        return fallback;
    },
    loginUrl() {
        // Trang nào đang có lựa chọn dở thì tự lưu lại lúc này
        window.dispatchEvent(new Event("storyline:before-login"));
        return `/Account/Login?next=${encodeURIComponent(window.location.pathname + window.location.search)}`;
    },
    goLogin(delay = 700) { setTimeout(() => { window.location.href = this.loginUrl(); }, delay); },
    bindLoginLinks() {
        const onAuthPage = /^\/account\/(login|register)/i.test(window.location.pathname);
        const next = this.nextUrl("");
        if (onAuthPage) {
            if (next) document.querySelectorAll('a[href="/Account/Login"], a[href="/Account/Register"], a[href^="/auth/external/"]')
                .forEach(a => { a.href = `${a.getAttribute("href")}?next=${encodeURIComponent(next)}`; });
            return;
        }
        document.addEventListener("click", e => {
            const link = e.target.closest?.('a[href="/Account/Login"]');
            if (!link) return;
            // Nút Đăng Nhập trên thanh menu vẫn về Hồ sơ như cũ, trừ khi khách đang chọn ghế
            if (link.closest("#preLoginAuthArea") && !/^\/booking\//i.test(window.location.pathname)) return;
            e.preventDefault();
            window.location.href = this.loginUrl();
        });
    },
    updateUserProfile(patch) {
        const u = this.getUser();
        if (!u) return null;
        const next = { ...u, ...patch };
        this.login(next);
        return next;
    },
    initials(name) {
        const p = (name || "NV").trim().split(/\s+/);
        return p.length >= 2 ? (p[0][0] + p[p.length - 1][0]).toUpperCase() : p[0].substring(0, 2).toUpperCase();
    },
    syncNavbar() {
        const u = this.getUser();
        const pre = document.getElementById("preLoginAuthArea");
        const post = document.getElementById("postLoginAuthArea");
        if (!pre || !post) return;
        pre.classList.toggle("d-none", !!u);
        post.classList.toggle("d-none", !u);
        if (u) {
            document.getElementById("navAvatarInitials").innerText = this.initials(u.name);
            document.getElementById("navUserName").innerText = u.name;
            document.getElementById("navUserPoints").innerText = `${u.points} điểm`;
            document.getElementById("ddUserName").innerText = u.name;
            document.getElementById("ddUserTier").innerText = `${u.tier} Member · ${u.memberCode || "SL-000000"}`;
        }
    }
};

// ============================================================================
// MOTION HELPERS (SCROLL REVEAL + 3D TILT GLARE)
// ============================================================================
window.StorylineMotion = {
    initReveal() {
        const els = document.querySelectorAll(".reveal-up");
        if (!("IntersectionObserver" in window)) { els.forEach(el => el.classList.add("is-visible")); return; }
        const obs = new IntersectionObserver((entries) => {
            entries.forEach(en => { if (en.isIntersecting) { en.target.classList.add("is-visible"); obs.unobserve(en.target); } });
        }, { threshold: 0.01, rootMargin: "80px 0px 80px 0px" });
        els.forEach(el => {
            const rect = el.getBoundingClientRect();
            if (rect.top < window.innerHeight + 80) {
                el.classList.add("is-visible");
            } else {
                obs.observe(el);
            }
        });
        setTimeout(() => {
            document.querySelectorAll(".reveal-up:not(.is-visible)").forEach(el => el.classList.add("is-visible"));
        }, 650);
    },
    initPosterTilt() {
        if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;
        document.querySelectorAll(".poster-tilt, .hero-floating-poster").forEach(card => {
            if (card.dataset.tiltBound) return;
            card.dataset.tiltBound = "1";
            card.addEventListener("mousemove", e => {
                const r = card.getBoundingClientRect();
                const px = (e.clientX - r.left) / r.width;
                const py = (e.clientY - r.top) / r.height;
                card.style.setProperty("--gx", `${(px * 100).toFixed(1)}%`);
                card.style.setProperty("--gy", `${(py * 100).toFixed(1)}%`);
                card.style.transform = `perspective(760px) rotateX(${(-(py - 0.5) * 8).toFixed(2)}deg) rotateY(${((px - 0.5) * 8).toFixed(2)}deg) translateY(-4px)`;
            });
            card.addEventListener("mouseleave", () => { card.style.transform = ""; });
        });
    }
};

// ============================================================================
// CUSTOMER QR IMAGE AND E-TICKET PNG EXPORT
// ============================================================================
window.StorylineQr = {
    async source(payload) {
        const response = await fetch("/api/customer/qr", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ payload })
        });
        if (!response.ok) throw new Error("QR image unavailable");
        const { png } = await response.json();
        return `data:image/png;base64,${png}`;
    },

    async show(image, payload) {
        image.removeAttribute("src");
        if (!payload) return;
        try {
            image.src = await this.source(payload);
        } catch {
            image.alt = "Chưa tải được mã QR";
            image.src = "data:,";
        }
    }
};

/* Điểm phim lấy từ đánh giá thật (thang 5 sao). Phim chưa ai đánh giá thì ghi rõ. */
window.StorylineRating = {
    html(rating) {
        return rating
            ? `<i class="bi bi-star-fill me-1"></i>${window.StorylineValidator.escapeHtml(rating)}`
            : "Chưa có đánh giá";
    }
};

window.StorylineTicketExport = {
    async downloadPng(ticket) {
        if (!ticket) return;
        if (!ticket.qrToken) {
            window.StorylineToast.show("Vé này không còn dùng để vào cổng nên không tải được ảnh vé.", "error");
            return;
        }
        const c = document.createElement("canvas");
        c.width = 820; c.height = 420;
        const ctx = c.getContext("2d");

        // Deep Cosmic Galaxy Card Background
        const bg = ctx.createLinearGradient(0, 0, 820, 420);
        bg.addColorStop(0, "#12092e");
        bg.addColorStop(0.55, "#2b1363");
        bg.addColorStop(1, "#6b1556");
        ctx.fillStyle = bg;
        ctx.beginPath();
        ctx.roundRect(0, 0, 820, 420, 26);
        ctx.fill();

        // Perforated divider line + ticket notches
        ctx.strokeStyle = "rgba(196, 181, 253, 0.35)";
        ctx.setLineDash([7, 7]);
        ctx.lineWidth = 2;
        ctx.beginPath(); ctx.moveTo(545, 28); ctx.lineTo(545, 392); ctx.stroke();
        ctx.setLineDash([]);

        ctx.fillStyle = "#080418";
        ctx.beginPath(); ctx.arc(545, 0, 18, 0, Math.PI * 2); ctx.fill();
        ctx.beginPath(); ctx.arc(545, 420, 18, 0, Math.PI * 2); ctx.fill();

        // Left Info Side
        ctx.fillStyle = "#7dd3fc";
        ctx.font = "800 14px 'Plus Jakarta Sans', sans-serif";
        ctx.fillText("STORYLINE CINEMA · E-TICKET", 36, 48);

        ctx.fillStyle = "#ffffff";
        ctx.font = "800 28px 'Plus Jakarta Sans', sans-serif";
        const title = (ticket.movie || "Phim").substring(0, 30);
        ctx.fillText(title, 36, 98);

        ctx.fillStyle = "rgba(226, 232, 240, 0.85)";
        ctx.font = "600 15px 'Plus Jakarta Sans', sans-serif";
        ctx.fillText(`${ticket.format || "2D"}  ·  Phân loại ${ticket.age || "P"}  ·  ${ticket.room || "Phòng 01"}`, 36, 130);

        const drawField = (lbl, val, x, y, valColor = "#ffffff") => {
            ctx.fillStyle = "rgba(203, 213, 225, 0.72)";
            ctx.font = "600 12px 'Plus Jakarta Sans', sans-serif";
            ctx.fillText(lbl, x, y);
            ctx.fillStyle = valColor;
            ctx.font = "800 18px 'Plus Jakarta Sans', sans-serif";
            ctx.fillText(val, x, y + 24);
        };

        drawField("SUẤT CHIẾU", `${ticket.time || "19:30"} · ${ticket.date || "04/12/2026"}`, 36, 182);
        drawField("GHẾ NGỒI", Array.isArray(ticket.seats) ? ticket.seats.join(", ") : (ticket.seats || "F07"), 36, 250, "#67e8f9");
        drawField("TỔNG THANH TOÁN", `${(ticket.total || 0).toLocaleString("vi-VN")}đ`, 300, 182, "#f9a8d4");
        drawField("TRẠNG THÁI", ticket.status || "Chưa soát vé", 300, 250, "#86efac");

        ctx.fillStyle = "rgba(226, 232, 240, 0.65)";
        ctx.font = "500 13px 'Plus Jakarta Sans', sans-serif";
        ctx.fillText("123 Điện Biên Phủ, P.15, Q. Bình Thạnh, TP.HCM · Hotline 1900 8888", 36, 378);

        // Right QR Stub — embed REAL scannable QR code for WinForms POS camera
        ctx.fillStyle = "#ffffff";
        ctx.beginPath();
        ctx.roundRect(584, 62, 196, 196, 16);
        ctx.fill();

        const ticketCode = String(ticket.code || "");
        const finishExport = () => {
            ctx.fillStyle = "#ffffff";
            ctx.textAlign = "center";
            ctx.font = "800 22px 'Plus Jakarta Sans', sans-serif";
            ctx.fillText(ticketCode, 682, 300);

            ctx.fillStyle = "rgba(226, 232, 240, 0.78)";
            ctx.font = "600 13px 'Plus Jakarta Sans', sans-serif";
            ctx.fillText("Quét mã QR tại cổng soát vé", 682, 330);
            ctx.fillText("Fast-Track 3 Giây", 682, 350);

            const link = document.createElement("a");
            link.download = `Storyline_Ticket_${ticketCode}.png`;
            link.href = c.toDataURL("image/png");
            link.click();
            window.StorylineToast.show(`Đã tải ảnh vé ${ticketCode}!`, "success");
        };

        try {
            const qrImg = new Image();
            qrImg.src = await window.StorylineQr.source(ticket.qrToken);
            await qrImg.decode();
            ctx.imageSmoothingEnabled = false;
            ctx.drawImage(qrImg, 594, 72, 176, 176);
            finishExport();
        } catch {
            window.StorylineToast.show("Chưa tạo được mã QR. Vui lòng thử tải ảnh vé lại.", "error");
        }
    }
};

// ============================================================================
// SHARED FRONTEND INTEGRITY VALIDATOR (PHONE, EMAIL, CCCD, OTP, PASSWORD)
// ============================================================================
/* ==================== ĐƠN ĐANG CHỜ THANH TOÁN VNPAY (TRẢ TIẾP / HỦY ĐƠN) ==================== */
window.StorylinePendingPayments = {
    timer: null,
    turn: 0,

    // match: lọc đơn cần hiện ở trang này. onChange: chạy sau khi có đơn bị hủy hoặc hết giờ.
    async render(box, { match = () => true, onChange = () => {} } = {}) {
        const turn = ++this.turn;
        let items = [];
        try {
            const res = await fetch("/api/customer/booking/pending", { cache: "no-store" });
            if (res.ok) items = (await res.json()).filter(match);
        } catch {}
        if (turn !== this.turn) return; // đã có lần tải mới hơn
        clearInterval(this.timer);
        const reload = () => { this.render(box, { match, onChange }); onChange(); };
        const esc = window.StorylineValidator.escapeHtml;

        box.classList.toggle("d-none", !items.length);
        box.innerHTML = !items.length ? "" : `
            <div class="fw-bold text-primary-theme mb-2">Đơn đang chờ thanh toán</div>` + items.map(p => `
            <div class="subtle-box p-3 mb-2" data-attempt="${esc(p.attemptId)}" style="border-left: 4px solid var(--bs-warning) !important;">
                <div class="fw-semibold text-primary-theme">${p.isAddOn ? "Bắp nước mua thêm · " : ""}${esc(p.movie)}</div>
                <div class="small text-secondary-theme tabular-nums">
                    ${esc(p.time)} · ${esc(p.room)}${p.isAddOn || !p.seats.length ? "" : ` · Ghế ${esc(p.seats.join(", "))}`}
                    ${p.products.length ? `<br>${p.products.map(x => `${esc(x.name)} ×${x.qty}`).join(", ")}` : ""}
                    <br>Đơn ${esc(p.orderCode)} · <strong>${p.amount.toLocaleString("vi-VN")}đ</strong> · còn <strong data-left></strong>
                </div>
                ${p.canResume ? "" : `<div class="small text-warning mt-1">Suất chiếu hoặc vé của đơn này đã thay đổi nên không trả tiếp được.</div>`}
                <div class="d-flex gap-2 mt-2">
                    ${p.canResume ? `<button type="button" class="btn-brand btn-sm" data-act="resume">Trả tiếp</button>` : ""}
                    <button type="button" class="btn-outline-theme btn-sm" data-act="cancel">Hủy đơn</button>
                </div>
            </div>`).join("");
        if (!items.length) return;

        box.querySelectorAll("[data-act]").forEach(btn => btn.addEventListener("click", async () => {
            const act = btn.dataset.act;
            const id = btn.closest("[data-attempt]").dataset.attempt;
            if (act === "cancel" && !window.confirm("Hủy đơn này? Nếu bạn vừa trả tiền xong, hãy chờ vài phút để rạp nhận kết quả thay vì hủy.")) return;
            btn.disabled = true;
            try {
                const res = await fetch(`/api/customer/booking/payment/${id}/${act}`, { method: "POST" });
                const data = await res.json().catch(() => ({}));
                if (res.ok && data.checkoutUrl) { window.location.assign(data.checkoutUrl); return; }
                window.StorylineToast.show(res.ok ? "Đã hủy đơn." : data.message || "Không thực hiện được. Vui lòng thử lại.", res.ok ? "success" : "error");
                reload();
            } catch {
                btn.disabled = false;
                window.StorylineToast.show("Lỗi kết nối máy chủ.", "error");
            }
        }));

        const loadedAt = Date.now();
        const tick = () => {
            const passed = Math.floor((Date.now() - loadedAt) / 1000);
            items.forEach(p => {
                const left = Math.max(0, p.secondsLeft - passed);
                box.querySelector(`[data-attempt="${p.attemptId}"] [data-left]`).textContent =
                    `${String(Math.floor(left / 60)).padStart(2, "0")}:${String(left % 60).padStart(2, "0")}`;
            });
            if (items.some(p => passed > p.secondsLeft)) reload();
        };
        tick();
        this.timer = setInterval(tick, 1000);
    }
};

window.StorylineValidator = {
    cleanPhone(v) { return String(v || "").replace(/[\s.-]/g, ""); },
    isValidPhone(v) { return /^(03|05|07|08|09)\d{8}$/.test(this.cleanPhone(v)); },
    isValidEmail(v) { const s = String(v || "").trim(); return s.length <= 254 && /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(s); },
    isValidOtp(v) { return /^\d{6}$/.test(String(v || "").trim()); },
    NAME_MSG: "Họ tên phải từ 2 đến 120 ký tự.",
    isValidName(v) { const n = String(v || "").trim().length; return n >= 2 && n <= 120; },
    // Ngày nhập dở có value rỗng nên phải xem validity. Trả về chuỗi rỗng khi hợp lệ hoặc để trống.
    birthDateError(input) {
        if (input.validity.badInput) return "Ngày sinh chưa nhập đủ hoặc không hợp lệ.";
        if (!input.value) return "";
        const today = new Date(Date.now() + 7 * 3600000).toISOString().slice(0, 10);
        const oldest = String(Number(today.slice(0, 4)) - 120) + today.slice(4);
        return input.value > today || input.value < oldest
            ? "Ngày sinh phải từ hôm nay trở về trước và không quá 120 năm." : "";
    },
    passwordChecks(pw) {
        const s = String(pw || "");
        return {
            len: s.length >= 8,
            upper: /[A-Z]/.test(s),
            lower: /[a-z]/.test(s),
            digit: /\d/.test(s),
            special: /[^A-Za-z0-9\s]/.test(s)
        };
    },
    isStrongPassword(pw) {
        const c = this.passwordChecks(pw);
        return c.len && c.upper && c.lower && c.digit && c.special;
    },
    STRONG_PW_MSG: "Mật khẩu phải từ 8 ký tự trở lên, gồm chữ HOA, chữ thường, chữ số và ký tự đặc biệt.",
    bindPasswordMeter(inputId, meterId) {
        const inp = document.getElementById(inputId);
        const box = document.getElementById(meterId);
        if (!inp || !box) return;
        const render = () => {
            const val = inp.value || "";
            if (!val) { box.classList.add("d-none"); return; }
            box.classList.remove("d-none");
            const c = this.passwordChecks(val);
            const score = [c.len, c.upper, c.lower, c.digit, c.special].filter(Boolean).length;
            const pct = Math.round((score / 5) * 100);
            const barCls = score <= 2 ? "bg-danger" : score <= 4 ? "bg-warning" : "bg-success";
            const label = score <= 2 ? "Yếu" : score <= 4 ? "Trung bình" : "Mạnh ✓";
            const pill = (ok, txt) => `<span class="badge ${ok ? 'bg-success bg-opacity-10 text-success' : 'bg-secondary bg-opacity-10 text-muted-theme'}" style="font-size:0.7rem;">${ok ? '✓' : '•'} ${txt}</span>`;
            box.innerHTML = `
                <div class="d-flex justify-content-between align-items-center mb-1" style="font-size:0.74rem;">
                    <span class="text-muted-theme">Độ mạnh mật khẩu</span>
                    <strong class="${score === 5 ? 'text-success' : score <= 2 ? 'text-danger' : 'text-warning'}">${label}</strong>
                </div>
                <div class="progress mb-2" style="height:5px;background:var(--bg-subtle);"><div class="progress-bar ${barCls}" style="width:${pct}%"></div></div>
                <div class="d-flex flex-wrap gap-1">${pill(c.len, '≥ 8 ký tự')}${pill(c.upper, 'Chữ HOA')}${pill(c.lower, 'Chữ thường')}${pill(c.digit, 'Số')}${pill(c.special, 'Ký tự đặc biệt')}</div>`;
        };
        inp.addEventListener("input", render);
    },
    escapeHtml(str) {
        return String(str ?? "")
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;");
    }
};
