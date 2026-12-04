// ============================================================================
// STORYLINE CINEMA - SHARED FRONTEND DATA, REAL MOVIE POSTERS, AUTH & THEME
// ============================================================================
window.StorylineData = {
    movies: [
        {
            id: "dm4", category: "now", title: "Kẻ Trộm Mặt Trăng 4", englishTitle: "Despicable Me 4",
            age: "C13", ageClass: "age-c13", format: "2D / 3D Atmos", tags: ["2D", "3D"],
            rating: "9.2", duration: 95, releaseDate: "05/12/2026",
            genre: "Hoạt hình, Hài hước", director: "Chris Renaud",
            cast: "Steve Carell, Kristen Wiig, Will Ferrell",
            language: "Phụ đề & Lồng tiếng",
            room: "Phòng 01", seatsLeft: 82, totalSeats: 140,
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
            age: "C16", ageClass: "age-c16", format: "IMAX / 2D", tags: ["IMAX", "2D"],
            rating: "8.9", duration: 166, releaseDate: "01/12/2026",
            genre: "Khoa học viễn tưởng", director: "Denis Villeneuve",
            cast: "Timothée Chalamet, Zendaya, Rebecca Ferguson",
            language: "Tiếng Anh - Phụ đề Việt",
            room: "Phòng 03", seatsLeft: 34, totalSeats: 140,
            synopsis: "Paul Atreides hợp nhất với Chani và người Fremen trên hành tinh cát Arrakis trong hành trình báo thù và đối mặt định mệnh của cả vũ trụ.",
            poster: "https://image.tmdb.org/t/p/w500/8b8R8l88Qje9dn9OE8PY0VCNxlf.jpg",
            backdrop: "https://image.tmdb.org/t/p/w1280/8b8R8l88Qje9dn9OE8PY0VCNxlf.jpg",
            showtimes: [
                { time: "16:30", room: "Phòng 03", format: "IMAX Laser", seatsLeft: 54 },
                { time: "19:45", room: "Phòng 03", format: "IMAX Laser", seatsLeft: 34 },
                { time: "22:15", room: "Phòng 04", format: "2D Phụ đề", seatsLeft: 62 }
            ]
        },
        {
            id: "kfp4", category: "now", title: "Kung Fu Panda 4", englishTitle: "Kung Fu Panda 4",
            age: "P", ageClass: "age-p", format: "2D Laser", tags: ["2D"],
            rating: "8.5", duration: 94, releaseDate: "28/11/2026",
            genre: "Hoạt hình, Võ thuật", director: "Mike Mitchell",
            cast: "Jack Black, Awkwafina, Viola Davis",
            language: "Lồng tiếng & Phụ đề",
            room: "Phòng 02", seatsLeft: 65, totalSeats: 120,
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
            rating: "9.4", duration: 102, releaseDate: "25/11/2026",
            genre: "Hoạt hình, Phiêu lưu", director: "Chris Sanders",
            cast: "Lupita Nyong'o, Pedro Pascal, Kit Connor",
            language: "Lồng tiếng & Phụ đề",
            room: "Phòng 04", seatsLeft: 26, totalSeats: 120,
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
            age: "C13", ageClass: "age-c13", format: "3D / IMAX", tags: ["3D", "IMAX"],
            rating: "8.4", duration: 115, releaseDate: "22/11/2026",
            genre: "Hành động, Giả tưởng", director: "Adam Wingard",
            cast: "Rebecca Hall, Brian Tyree Henry, Dan Stevens",
            language: "Tiếng Anh - Phụ đề Việt",
            room: "Phòng 03", seatsLeft: 51, totalSeats: 140,
            synopsis: "Kong và Godzilla buộc phải hợp sức đối đầu với một mối đe dọa khổng lồ chưa từng được biết đến ẩn sâu bên dưới Trái Đất Rỗng.",
            poster: "https://image.tmdb.org/t/p/w500/z1p34vh7dEOnLDmyCrlUVLuoDzd.jpg",
            backdrop: "https://image.tmdb.org/t/p/w1280/z1p34vh7dEOnLDmyCrlUVLuoDzd.jpg",
            showtimes: [
                { time: "15:45", room: "Phòng 05", format: "3D Atmos", seatsLeft: 66 },
                { time: "18:30", room: "Phòng 05", format: "3D Atmos", seatsLeft: 51 },
                { time: "21:30", room: "Phòng 03", format: "IMAX Laser", seatsLeft: 42 }
            ]
        },
        {
            id: "exhuma", category: "now", title: "Exhuma: Quật Mộ Trùng Ma", englishTitle: "Exhuma",
            age: "C16", ageClass: "age-c16", format: "2D Atmos", tags: ["2D"],
            rating: "8.7", duration: 134, releaseDate: "20/11/2026",
            genre: "Kinh dị, Bí ẩn", director: "Jang Jae-hyun",
            cast: "Choi Min-sik, Kim Go-eun, Lee Do-hyun",
            language: "Tiếng Hàn - Phụ đề Việt",
            room: "Phòng 05", seatsLeft: 18, totalSeats: 100,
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
            age: "C18", ageClass: "age-c18", format: "IMAX / 3D", tags: ["IMAX", "3D"],
            rating: "Sắp chiếu", duration: 127, releaseDate: "12/12/2026",
            genre: "Hành động, Hài hước", director: "Shawn Levy",
            cast: "Ryan Reynolds, Hugh Jackman",
            language: "Tiếng Anh - Phụ đề Việt",
            room: "Phòng 03", seatsLeft: 0, totalSeats: 140,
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
            synopsis: "Trụ sở cảm xúc trong tâm trí Riley bước vào tuổi thiếu niên bất ngờ chào đón những cảm xúc mới đầy hỗn loạn.",
            poster: "https://image.tmdb.org/t/p/w500/vpnVM9B6NMmQpWeZvzLvDESb2QY.jpg",
            backdrop: "https://image.tmdb.org/t/p/w1280/vpnVM9B6NMmQpWeZvzLvDESb2QY.jpg",
            showtimes: []
        },
        {
            id: "glad2", category: "upcoming", title: "Võ Sĩ Giác Đấu II", englishTitle: "Gladiator II",
            age: "C18", ageClass: "age-c18", format: "IMAX", tags: ["IMAX"],
            rating: "Sắp chiếu", duration: 148, releaseDate: "25/12/2026",
            genre: "Sử thi, Hành động", director: "Ridley Scott",
            cast: "Paul Mescal, Pedro Pascal, Denzel Washington",
            language: "Tiếng Anh - Phụ đề Việt",
            room: "Phòng 03", seatsLeft: 0, totalSeats: 140,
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
// THEME MANAGER (LIGHT DEFAULT / DARK TOGGLE WITH SMOOTH SPIN)
// ============================================================================
window.StorylineTheme = {
    KEY: "storyline_theme",
    init() {
        const saved = localStorage.getItem(this.KEY) || "light";
        this.apply(saved);
    },
    apply(theme) {
        document.documentElement.setAttribute("data-theme", theme);
        localStorage.setItem(this.KEY, theme);
        const icon = document.getElementById("themeToggleIcon");
        if (icon) {
            icon.className = theme === "dark" ? "bi bi-sun-fill" : "bi bi-moon-stars-fill";
        }
    },
    toggle() {
        const cur = document.documentElement.getAttribute("data-theme") || "light";
        const btn = document.getElementById("btnThemeToggle");
        if (btn) {
            btn.classList.remove("theme-spin");
            void btn.offsetWidth;
            btn.classList.add("theme-spin");
        }
        this.apply(cur === "dark" ? "light" : "dark");
    }
};

// ============================================================================
// AUTH & TICKET STORE (LOCALSTORAGE DEMO)
// ============================================================================
window.StorylineAuth = {
    KEY: "storyline_member_demo",
    TICKETS_KEY: "storyline_tickets_demo",
    getUser() {
        try { const r = localStorage.getItem(this.KEY); return r ? JSON.parse(r) : null; } catch { return null; }
    },
    login(user) {
        localStorage.setItem(this.KEY, JSON.stringify(user));
        this.syncNavbar();
    },
    logout() {
        localStorage.removeItem(this.KEY);
        this.syncNavbar();
    },
    getTickets() {
        const defaults = [
            {
                code: "VE882194", movie: "Kẻ Trộm Mặt Trăng 4", room: "Phòng 01", format: "2D Phụ đề",
                date: "04/12/2026", time: "19:30", seats: ["F06", "F07"], total: 320000,
                age: "C13", status: "Chưa soát vé", phone: "0912345678"
            },
            {
                code: "VE771203", movie: "Dune: Hành Tinh Cát 2", room: "Phòng 03", format: "IMAX Laser",
                date: "15/11/2026", time: "20:00", seats: ["E06", "E07"], total: 360000,
                age: "C16", status: "Đã vào rạp", phone: "0912345678"
            }
        ];
        try {
            const raw = localStorage.getItem(this.TICKETS_KEY);
            return raw ? JSON.parse(raw) : defaults;
        } catch { return defaults; }
    },
    addTicket(ticket) {
        const list = this.getTickets();
        list.unshift(ticket);
        localStorage.setItem(this.TICKETS_KEY, JSON.stringify(list));
    },
    findTicket(query) {
        const q = (query || "").trim().toUpperCase();
        return this.getTickets().find(t => t.code.toUpperCase() === q || (t.phone && t.phone === q));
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
            document.getElementById("navUserPoints").innerText = `${u.points}đ`;
            document.getElementById("ddUserName").innerText = u.name;
            document.getElementById("ddUserTier").innerText = `${u.tier} Member · SL-882194`;
        }
    }
};

// ============================================================================
// GLOBAL SCROLL REVEAL & 3D POSTER TILT HELPER
// ============================================================================
window.StorylineMotion = {
    initReveal() {
        const els = document.querySelectorAll(".reveal-up");
        if (!("IntersectionObserver" in window)) {
            els.forEach(el => el.classList.add("is-visible"));
            return;
        }
        const obs = new IntersectionObserver((entries) => {
            entries.forEach(en => {
                if (en.isIntersecting) {
                    en.target.classList.add("is-visible");
                    obs.unobserve(en.target);
                }
            });
        }, { threshold: 0.08 });
        els.forEach(el => obs.observe(el));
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
            card.addEventListener("mouseleave", () => {
                card.style.transform = "";
            });
        });
    }
};
