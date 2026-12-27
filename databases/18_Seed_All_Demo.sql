/*
  DỮ LIỆU DEMO TỔNG HỢP · CinemaManagement · schema 17
  Mở database demo đã chạy migration 17 và chạy nguyên file trong SSMS.
  Hoặc: sqlcmd -S <server> -d CinemaManagement -E -b -f 65001 -y 0 -i 18_Seed_All_Demo.sql
  Có thể bỏ các seed tùy chọn 03, 04, 06, 07, 11 khi dựng database mới.
  Tài khoản thử: sl18.staff / sl18.manager / sl18.admin / sl18.linh (khách Web).
  Mật khẩu demo: CinemaDemo18! (chỉ sử dụng trên database phát triển/thử nghiệm).
  Thời điểm giao dịch, hợp đồng, trạng thái phát hành tại rạp và nhóm tuổi là dữ liệu mô phỏng.
  Ngày phát hành là ngày phát hành gốc, không phải lịch tái chiếu của rạp mẫu.
  Transaction và khóa chung đảm bảo chỉ nạp bộ giao dịch một lần; chạy lại vẫn xuất JSON cộng đồng.
  Cột CustomerCommunityJson cuối cùng dùng cho App_Data/customer-community.json của Web.
  Với kho cộng đồng trống, lưu toàn bộ giá trị cột thành UTF-8 trước khi mở Web. Nếu đã có dữ liệu,
  ghép các mục theo ID với kho hiện tại khi Web đang dừng.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;

IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE class=0 AND name='CinemaSchemaVersion'
               AND TRY_CONVERT(int,value)=17)
    THROW 51218, N'Chọn đúng database demo đã nâng cấp đến schema 17.', 1;

DECLARE @now datetime2(0)=SYSUTCDATETIME();
DECLARE @today date=CONVERT(date, DATEADD(hour,7,@now));
DECLARE @midnight datetime2(0)=DATEADD(hour,-7,CONVERT(datetime2(0),@today));
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @locked int;
    EXEC @locked=sys.sp_getapplock @Resource=N'Cinema.Seed.AllDemo.18', @LockMode='Exclusive',
        @LockOwner='Transaction', @LockTimeout=30000;
    IF @locked<0 THROW 51218, N'Không thể lấy khóa nạp dữ liệu mẫu.', 1;

    IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE class=0 AND name='CinemaAllDemo18')
    BEGIN
        -- Chỉ tạo tài khoản riêng của bộ mẫu. Trùng mã ngoài bộ mẫu sẽ rollback.
        DECLARE @passwordHash nvarchar(512)=N'AQAAAAIAAYagAAAAEF2GrR/iaQmhWEVA1Co55m0MN9r9uUbWICDsl3D/LjQDAxqBHC6xtAlQEbbayIZwSA==';
        INSERT dbo.UserAccounts(LoginName,DisplayName,Email,Phone,EmailVerifiedAtUtc,EmployeeCode,
            PasswordHash,RoleCode,IsActive,CreatedAtUtc)
        SELECT N'sl18.'+loginName,displayName,loginName+N'@sl18.example.invalid',phone,
            DATEADD(day,-45,@now),employeeCode,@passwordHash,roleCode,active,DATEADD(day,-45,@now)
        FROM (VALUES
            ('admin',N'An · Quản trị',NULL,'SL18-AD','Admin',1),
            ('manager',N'Minh · Quản lý',NULL,'SL18-QL','Manager',1),
            ('staff',N'Hà · Thu ngân',NULL,'SL18-TN','Employee',1),
            ('off',N'Nhân viên đã nghỉ',NULL,'SL18-OFF','Employee',0),
            ('linh',N'Đỗ Khánh Linh','0900018011',NULL,'Customer',1),
            ('nam',N'Trần Minh Nam','0900018012',NULL,'Customer',1)
        ) a(loginName,displayName,phone,employeeCode,roleCode,active);
        DECLARE @admin int=(SELECT UserAccountId FROM dbo.UserAccounts WHERE LoginName='sl18.admin'),
                @manager int=(SELECT UserAccountId FROM dbo.UserAccounts WHERE LoginName='sl18.manager'),
                @staff int=(SELECT UserAccountId FROM dbo.UserAccounts WHERE LoginName='sl18.staff'),
                @customer int=(SELECT UserAccountId FROM dbo.UserAccounts WHERE LoginName='sl18.linh');

        -- Cùng bộ quyền mặc định với bootstrap Web. Giữ cấu hình phân quyền đã được chỉnh.
        INSERT dbo.RolePermissions(RoleCode,FeatureCode,ActionCode,UpdatedByUserId)
        SELECT g.roleCode,g.feature,a.value,@admin
        FROM (VALUES ('Employee','sales','View,Create'),('Employee','checkin','View,Create'),
            ('Employee','members','View,Create,Edit'),('Employee','refunds','View,Create'),
            ('Employee','shifts','View,Create,Edit'),('Manager','reports','View,Export'),
            ('Manager','movies','View,Edit'),('Manager','auditoriums','View,Edit'),
            ('Manager','showtimes','View,Create,Edit'),('Manager','inventory','View,Create,Edit,Delete'),
            ('Manager','members','View,Create,Edit')) g(roleCode,feature,actions)
        CROSS APPLY STRING_SPLIT(g.actions,',') a
        WHERE NOT EXISTS(SELECT 1 FROM dbo.RolePermissions p WHERE p.RoleCode=g.roleCode)
          AND NOT EXISTS(SELECT 1 FROM dbo.AuditLogs l WHERE l.ActionCode='PermissionsUpdated'
              AND l.EntityType='Role' AND l.EntityKey=g.roleCode);
        IF NOT EXISTS(SELECT 1 FROM dbo.CinemaSettings WHERE CinemaSettingsId=1)
            INSERT dbo.CinemaSettings(CinemaSettingsId,CinemaName,Address,Hotline,OpensAtLocal,ClosesAtLocal,
                SeatHoldMinutes,SalesCutoffMinutes,RefundCutoffMinutes,FixedRefundFee,GateOpensBeforeMinutes,GateClosesAfterStartMinutes)
            VALUES(1,N'Storyline Cinema · Rạp mẫu',N'18 Đường Điện Ảnh, TP. Hồ Chí Minh','02800001800',
                '08:00','23:45',10,5,60,10000,30,15);

        INSERT dbo.Members(MemberCode,UserAccountId,FullName,Phone,Email,BirthDate,GenderCode,TermsVersion,TermsAcceptedAtUtc,JoinedAtUtc)
        VALUES('SL18-U22',@customer,N'Đỗ Khánh Linh','0900018011','linh@sl18.example.invalid',
            DATEADD(year,-20,@today),'Female','1',DATEADD(day,-44,@now),DATEADD(day,-44,@now));
        DECLARE @member int=SCOPE_IDENTITY();
        INSERT dbo.Members(MemberCode,UserAccountId,FullName,Phone,Email,BirthDate,GenderCode,TermsVersion,TermsAcceptedAtUtc,JoinedAtUtc)
        SELECT 'SL18-WEB-NAM',UserAccountId,DisplayName,Phone,Email,DATEADD(year,-28,@today),'Male','1',
            DATEADD(day,-44,@now),DATEADD(day,-44,@now)
        FROM dbo.UserAccounts WHERE LoginName='sl18.nam';
        INSERT dbo.PointTransactions(MemberId,EntryType,TierPointsDelta,SpendablePointsDelta,Note,CreatedByUserId,CreatedAtUtc)
        VALUES(@member,'Adjust',100,1600,N'Số dư đầu kỳ cho hồ sơ thử U22',@admin,DATEADD(day,-44,@now));

        -- Bộ 40 hội viên của script 11: chỉ ghi điểm khởi tạo cho hồ sơ vừa tạo.
        DECLARE @Demo TABLE
        (
            MemberCode varchar(24) NOT NULL PRIMARY KEY,
            FullName nvarchar(120) NOT NULL,
            Phone varchar(20) NOT NULL,
            Email nvarchar(254) NULL,
            BirthDate date NOT NULL,
            GenderCode varchar(12) NULL,
            IsActive bit NOT NULL,
            TierCode varchar(12) NOT NULL,
            TierPoints bigint NOT NULL,
            SpendablePoints bigint NOT NULL
        );
        DECLARE @Inserted TABLE (MemberId int NOT NULL PRIMARY KEY, MemberCode varchar(24) NOT NULL);

        INSERT INTO @Demo
        SELECT
            'MEM-DEMO-' + RIGHT('000' + CONVERT(varchar(3), member.RowNumber), 3),
            member.FullName,
            '09000001' + RIGHT('00' + CONVERT(varchar(2), member.RowNumber), 2),
            CASE WHEN member.RowNumber % 3 <> 0 THEN CONCAT('cinema-member-', member.RowNumber, '@example.invalid') END,
            DATEADD(day, 97 * (member.RowNumber - 1), CONVERT(date, '1988-02-01')),
            member.GenderCode,
            CASE WHEN member.RowNumber IN (18, 31, 40) THEN 0 ELSE 1 END,
            CASE WHEN member.RowNumber <= 20 THEN 'Silver' WHEN member.RowNumber <= 32 THEN 'Gold' ELSE 'Diamond' END,
            CASE WHEN member.RowNumber <= 4 THEN 0
                 WHEN member.RowNumber <= 20 THEN (member.RowNumber - 4) * 105
                 WHEN member.RowNumber <= 32 THEN 2000 + (member.RowNumber - 21) * 180
                 ELSE 5000 + (member.RowNumber - 33) * 210 END,
            CASE WHEN member.RowNumber <= 4 THEN 0
                 WHEN member.RowNumber = 5 THEN 70
                 WHEN member.RowNumber <= 20 THEN (member.RowNumber - 4) * 75
                 WHEN member.RowNumber <= 32 THEN 250 + (member.RowNumber - 21) * 110
                 ELSE 650 + (member.RowNumber - 33) * 150 END
        FROM (VALUES
            (1,  N'Nguyễn Minh Anh',       'Female'),
            (2,  N'Trần Hoàng Nam',        'Male'),
            (3,  N'Lê Ngọc Linh',          'Female'),
            (4,  N'Phạm Gia Bảo',          'Male'),
            (5,  N'Võ Thanh Hà',           'Female'),
            (6,  N'Đặng Minh Quân',        'Male'),
            (7,  N'Bùi Thu Trang',         'Female'),
            (8,  N'Đỗ Đức Anh',            'Male'),
            (9,  N'Ngô Hà My',             'Female'),
            (10, N'Hồ Tuấn Kiệt',          'Male'),
            (11, N'Dương Khánh Linh',      'Female'),
            (12, N'Phan Quốc Huy',         'Male'),
            (13, N'Lý Bảo Trâm',           'Female'),
            (14, N'Trịnh Thành Đạt',       'Male'),
            (15, N'Nguyễn Hồng Nhung',     'Female'),
            (16, N'Trần Anh Dũng',         'Male'),
            (17, N'Lê Thảo Nguyên',        'Female'),
            (18, N'Phạm Quang Vinh',       'Male'),
            (19, N'Vũ Nhật Vy',            'Female'),
            (20, N'Đinh Hải Đăng',         'Male'),
            (21, N'Nguyễn Phương Mai',     'Female'),
            (22, N'Trần Đức Thịnh',        'Male'),
            (23, N'Lê Yến Nhi',            'Female'),
            (24, N'Phạm Minh Khang',       'Male'),
            (25, N'Võ Tú Uyên',            'Female'),
            (26, N'Bùi Thiên Phúc',        'Male'),
            (27, N'Đỗ Quỳnh Chi',          'Female'),
            (28, N'Ngô Gia Hưng',          'Male'),
            (29, N'Hồ Thanh Tâm',          NULL),
            (30, N'Phan Hữu Phước',        'Male'),
            (31, N'Dương Ngọc Hân',        'Female'),
            (32, N'Lý Tiến Đạt',           'Male'),
            (33, N'Nguyễn Hương Giang',    'Female'),
            (34, N'Trần Quốc Bảo',         'Male'),
            (35, N'Lê Mai Phương',         'Female'),
            (36, N'Phạm Xuân Hiếu',        'Male'),
            (37, N'Vũ An Nhiên',           'Female'),
            (38, N'Đặng Khánh Bình',       NULL),
            (39, N'Bùi Thanh Vy',          'Female'),
            (40, N'Đỗ Hoàng Long',         'Male')
        ) AS member (RowNumber, FullName, GenderCode);

        INSERT INTO dbo.Members
            (MemberCode, FullName, Phone, Email, BirthDate, GenderCode,
             TermsAcceptedAtUtc, TermsVersion, IsActive, JoinedAtUtc)
        OUTPUT inserted.MemberId, inserted.MemberCode INTO @Inserted (MemberId, MemberCode)
        SELECT demo.MemberCode, demo.FullName, demo.Phone, demo.Email, demo.BirthDate, demo.GenderCode,
               @now, '1', demo.IsActive, @now
        FROM @Demo AS demo
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM dbo.Members AS existing WITH (UPDLOCK, HOLDLOCK)
            WHERE existing.MemberCode = demo.MemberCode OR existing.Phone = demo.Phone OR existing.Email = demo.Email
        );

        INSERT INTO dbo.PointTransactions
            (MemberId, EntryType, TierPointsDelta, SpendablePointsDelta, Note, CreatedByUserId)
        SELECT added.MemberId, 'Adjust', demo.TierPoints, demo.SpendablePoints, N'Khởi tạo điểm demo', @admin
        FROM @Inserted AS added
        INNER JOIN @Demo AS demo ON demo.MemberCode = added.MemberCode
        WHERE demo.TierPoints > 0 OR demo.SpendablePoints > 0;

        UPDATE member
        SET TierCode = demo.TierCode
        FROM dbo.Members AS member
        INNER JOIN @Inserted AS added ON added.MemberId = member.MemberId
        INNER JOIN @Demo AS demo ON demo.MemberCode = added.MemberCode
        WHERE demo.TierCode <> member.TierCode;

        DECLARE @films TABLE(code varchar(12) PRIMARY KEY,title nvarchar(200),genre nvarchar(80),synopsis nvarchar(600),
            castText nvarchar(400),minutes smallint,rating varchar(4),released date,distributor nvarchar(160),
            poster nvarchar(1000),video varchar(11),license varchar(16),releaseStatus varchar(16));
        -- Nguồn trang phim và poster: galaxycine.vn/dat-ve/mat-biec/ và movies.disney.com/{coco,inside-out-2,moana}.
        -- Video lần lượt của Galaxy Studio, Pixar, Pixar và Walt Disney Animation Studios.
        INSERT @films VALUES
        ('MATBIEC',N'Mắt Biếc',N'Tâm lý, tình cảm',N'Ngạn giữ tình cảm với Hà Lan từ tuổi thơ ở làng Đo Đo đến khi hai người chọn những con đường khác nhau.',
         N'Trần Nghĩa, Trúc Anh, Trần Phong, Khánh Vân',117,'C16','20191220',N'Galaxy Studio',
         N'https://cdn.galaxycine.vn/media/2019/11/29/300x450-mat-biec_1575021183171.jpg','ITlQ0oU7tDA','Approved','NowShowing'),
        ('COCO',N'Coco',N'Hoạt hình, âm nhạc',N'Miguel đi tìm người thân trong thế giới của những người đã khuất để hiểu vì sao gia đình mình từng cấm âm nhạc.',
         N'Anthony Gonzalez, Gael García Bernal, Benjamin Bratt',106,'P','20171027',N'Walt Disney Studios Motion Pictures',
         N'https://lumiere-a.akamaihd.net/v1/images/p_coco_19736_fd5fa537.jpeg','xlnPHQ3TLX8','Approved','NowShowing'),
        ('INSIDEOUT2',N'Inside Out 2',N'Hoạt hình, gia đình',N'Riley bước vào tuổi thiếu niên. Trong đầu cô bé, nhóm cảm xúc cũ phải tìm cách chung sống với Lo Âu.',
         N'Amy Poehler, Maya Hawke, Kensington Tallman',96,'P','20240614',N'Walt Disney Studios Motion Pictures',
         N'https://lumiere-a.akamaihd.net/v1/images/p_insideout2_now_available_disneyplus_d24c051c.jpeg','LEjhY15eCx0','Pending','ComingSoon'),
        ('MOANA',N'Moana',N'Hoạt hình, phiêu lưu',N'Moana rời đảo quê nhà, tìm á thần Maui và học cách dẫn đường trên biển để cứu cộng đồng của mình.',
         N'Auli''i Cravalho, Dwayne Johnson, Rachel House',107,'P','20161123',N'Walt Disney Studios Motion Pictures',
         N'https://lumiere-a.akamaihd.net/v1/images/p_moana_20530_214883e3.jpeg','LKFuXETZUsI','Withdrawn','Stopped');
        INSERT dbo.Distributors(Name,ContactName,Email,Note)
        SELECT DISTINCT distributor,N'Liên hệ mô phỏng',CASE WHEN code='MATBIEC' THEN 'galaxy' ELSE 'disney' END+'@sl18.example.invalid',
            N'Liên hệ thử nghiệm của rạp mẫu.' FROM @films f
        WHERE NOT EXISTS(SELECT 1 FROM dbo.Distributors d WHERE d.Name=f.distributor);
        INSERT dbo.Movies(Title,Genre,Synopsis,CastText,DurationMinutes,AgeRating,PosterUrl,TrailerUrl,ReleaseDate,
            DistributorName,ContractNumber,LicenseStartDate,LicenseEndDate,LicenseStatus,ReleaseStatus,ApprovedByUserId,ApprovedAtUtc)
        SELECT title,genre,synopsis,castText,minutes,rating,poster,CONCAT('https://www.youtube.com/watch?v=',video),released,
            distributor,'SL18-'+code,DATEADD(day,-32,@today),DATEADD(day,IIF(license='Withdrawn',-1,90),@today),
            license,releaseStatus,IIF(license='Pending',NULL,@manager),IIF(license='Pending',NULL,DATEADD(day,-33,@now))
        FROM @films;

        DECLARE @rooms TABLE(n int PRIMARY KEY,roomId int UNIQUE);
        INSERT dbo.Auditoriums(AuditoriumCode,AuditoriumName,Supports3D,[RowCount],ColumnCount)
        SELECT CONCAT('SL18-P',n),CONCAT(N'Rạp mẫu · Phòng ',n),IIF(n%2=0,1,0),4,8
        FROM (VALUES(1),(2),(3),(4),(5),(6),(7),(8)) v(n);
        INSERT @rooms SELECT CONVERT(int,RIGHT(AuditoriumCode,1)),AuditoriumId FROM dbo.Auditoriums WHERE AuditoriumCode LIKE 'SL18-P[1-8]';
        INSERT dbo.Seats(AuditoriumId,SeatCode,RowNumber,ColumnNumber,SeatType)
        SELECT r.roomId,CONCAT(CHAR(64+y.n),x.n),y.n,x.n,CASE y.n WHEN 4 THEN 'Sweetbox' WHEN 3 THEN 'VIP' ELSE 'Standard' END
        FROM @rooms r CROSS JOIN (VALUES(1),(2),(3),(4)) y(n) CROSS JOIN (VALUES(1),(2),(3),(4),(5),(6),(7),(8)) x(n)
        WHERE y.n<4 OR x.n%2=1;
        -- Lịch 7 ngày, cộng một suất quá khứ, một suất hủy vì sự cố và một suất sắp mở cổng.
        DECLARE @showPlan TABLE(room int,starts datetime2(0),film varchar(12),sales varchar(16),PRIMARY KEY(room,starts));
        INSERT @showPlan
        SELECT r.n,DATEADD(hour,24*d.n+t.h,@midnight),IIF((r.n+t.h)%2=0,'MATBIEC','COCO'),
            IIF(d.n=7,'Scheduled','OnSale')
        FROM @rooms r CROSS JOIN (VALUES(0),(1),(2),(3),(4),(5),(6),(7)) d(n) CROSS JOIN (VALUES(10),(15),(20)) t(h)
        WHERE d.n>0 OR (r.n<>3 AND DATEADD(hour,t.h,@midnight)>@now);
        INSERT @showPlan VALUES (1,DATEADD(hour,-6,@now),'MATBIEC','SalesClosed'),
            (2,DATEADD(day,1,DATEADD(hour,6,@midnight)),'COCO','Cancelled'),
            (3,DATEADD(minute,10,@now),'COCO','OnSale');
        INSERT dbo.Showtimes(MovieId,AuditoriumId,FormatCode,StartsAtUtc,EndsAtUtc,RoomBusyUntilUtc,SalesStatus,CreatedByUserId)
        SELECT m.MovieId,r.roomId,IIF(p.film='COCO' AND r.n%2=0,'3D','2D'),p.starts,
            DATEADD(minute,m.DurationMinutes,p.starts),DATEADD(minute,m.DurationMinutes+15,p.starts),p.sales,@manager
        FROM @showPlan p JOIN @rooms r ON r.n=p.room JOIN dbo.Movies m ON m.ContractNumber='SL18-'+p.film;
        INSERT dbo.ShowtimeSeats(ShowtimeId,SeatId,AuditoriumId,SeatType,IsBlocked)
        SELECT s.ShowtimeId,c.SeatId,c.AuditoriumId,c.SeatType,IIF(c.SeatCode='B8',1,0)
        FROM dbo.Showtimes s JOIN @rooms r ON r.roomId=s.AuditoriumId JOIN dbo.Seats c ON c.AuditoriumId=r.roomId;
        INSERT dbo.TicketPriceRules(ShowtimeId,RuleName,RuleType,SeatType,Amount,Priority)
        SELECT s.ShowtimeId,CONCAT(N'Giá rạp mẫu · ',p.t),'Base',p.t,p.price,100
        FROM dbo.Showtimes s JOIN @rooms r ON r.roomId=s.AuditoriumId
        CROSS JOIN (VALUES('Standard',80000),('VIP',100000),('Sweetbox',150000)) p(t,price);
        -- Ca mẫu và giá trị bàn giao khớp với mệnh giá kiểm đếm và hóa đơn bên dưới.
        INSERT dbo.PosTerminals(TerminalCode,TerminalName) VALUES ('SL18-QUAY',N'Quầy rạp mẫu');
        INSERT dbo.ShiftTemplates(Label,StartLocal,EndLocal)
        SELECT v.label,v.startTime,v.endTime FROM (VALUES(N'Ca sáng','08:00','14:00'),(N'Ca chiều','14:00','20:00'),
            (N'Ca tối','20:00','02:00')) v(label,startTime,endTime)
        WHERE NOT EXISTS(SELECT 1 FROM dbo.ShiftTemplates t WHERE t.Label=v.label);
        INSERT dbo.Shifts(ShiftCode,EmployeeUserId,TerminalCode,WorkDateLocal,ShiftLabel,OpenedAtUtc,
            OpeningCash,Status,ClosedAtUtc,CashReceived,CashRefunded,CashCounted,ClosingNote,ReviewedByUserId,ReviewedAtUtc,ReviewNote)
        SELECT 'SL18-'+s.state,@staff,'SL18-QUAY',CONVERT(date,DATEADD(hour,7,DATEADD(day,s.dayOffset,@now))),
            N'Ca mẫu',DATEADD(hour,-2,DATEADD(day,s.dayOffset,@now)),100000,s.state,
            IIF(s.state='Open',NULL,DATEADD(day,s.dayOffset,@now)),s.received,s.refunded,s.counted,
            IIF(s.state='Closed',N'Thiếu 1.000đ, chờ quản lý đối chiếu.',NULL),
            IIF(s.state='Reconciled',@manager,NULL),IIF(s.state='Reconciled',DATEADD(minute,5,DATEADD(day,s.dayOffset,@now)),NULL),
            IIF(s.state='Reconciled',N'Đã đối chiếu hóa đơn với tiền bàn giao.',NULL)
        FROM (VALUES('Open',0,NULL,NULL,NULL),('Closed',-1,0,0,99000),('Reconciled',-2,80000,0,180000))
            s(state,dayOffset,received,refunded,counted);
        INSERT dbo.ShiftCashCounts(ShiftId,Denomination,Quantity)
        SELECT s.ShiftId,d.denom,d.qty FROM (VALUES('Closed',50000,1),('Closed',20000,2),('Closed',5000,1),('Closed',2000,2),
            ('Reconciled',100000,1),('Reconciled',50000,1),('Reconciled',20000,1),('Reconciled',10000,1)) d(state,denom,qty)
        JOIN dbo.Shifts s ON s.ShiftCode='SL18-'+d.state;

        DECLARE @productPlan TABLE(code varchar(12),name nvarchar(100),category varchar(12),info nvarchar(200),
            image varchar(30),listPrice int,salePrice int,stock int);
        INSERT @productPlan VALUES ('COMBO',N'Combo bắp và nước','Combo',N'Một bắp vừa và một nước cola.','combo.jpg',55000,50000,30),
            ('BAP',N'Bắp bơ vừa','Popcorn',N'Bắp rang bơ cỡ vừa.','popcorn.jpg',45000,NULL,18),
            ('COLA',N'Cola mát','Drink',N'Ly 500 ml.','cola.jpg',25000,NULL,2),
            ('KHOAI',N'Khoai tây chiên','Snack',N'Phần khoai chiên, đang chờ nhập.','fries.jpg',30000,NULL,0);
        INSERT dbo.Products(ProductCode,ProductName,CategoryCode,Description,ImageUrl,ListPrice,SalePrice)
        SELECT 'SL18-'+code,name,category,info,'/images/concessions/demo/'+image,listPrice,salePrice FROM @productPlan;
        INSERT dbo.StockMovements(ProductId,MovementType,QuantityDelta,UnitCost,SupplierName,Note,CreatedByUserId,CreatedAtUtc)
        SELECT p.ProductId,'Receipt',v.stock,v.listPrice/2,N'Kho hàng mẫu',N'Nhập đầu kỳ',@manager,DATEADD(day,-10,@now)
        FROM @productPlan v JOIN dbo.Products p ON p.ProductCode='SL18-'+v.code WHERE stock>0;

        DECLARE @main int=(SELECT ShowtimeId FROM dbo.Showtimes s JOIN @rooms r ON r.roomId=s.AuditoriumId
                    WHERE r.n=1 AND s.StartsAtUtc=DATEADD(hour,39,@midnight)),
                @past int=(SELECT ShowtimeId FROM dbo.Showtimes s JOIN @rooms r ON r.roomId=s.AuditoriumId
                    WHERE r.n=1 AND s.SalesStatus='SalesClosed'),
                @incident int=(SELECT ShowtimeId FROM dbo.Showtimes s JOIN @rooms r ON r.roomId=s.AuditoriumId
                    WHERE r.n=2 AND s.SalesStatus='Cancelled'),
                @gate int=(SELECT ShowtimeId FROM dbo.Showtimes s JOIN @rooms r ON r.roomId=s.AuditoriumId
                    WHERE r.n=3 AND s.StartsAtUtc=DATEADD(minute,10,@now)),
                @combo int=(SELECT ProductId FROM dbo.Products WHERE ProductCode='SL18-COMBO');
        -- Mỗi dòng là một hóa đơn. baseSeat/qty cũng tạo ảnh chụp ghế và giá của lần mua.
        DECLARE @scenes TABLE(code varchar(16) PRIMARY KEY,showId int,channel varchar(3),state varchar(16),method varchar(8),
            baseSeat int,qty int,combos int,discount int,minutesAgo int);
        INSERT @scenes VALUES
            ('CASH',@past,'POS','Paid','Cash',1,1,0,0,2940),
            ('QR',@main,'POS','Paid','VietQR',1,1,1,0,50),
            ('POSBANK',@main,'POS','Paid','VNPAY',2,1,0,0,45),
            ('GROUP',@main,'Web','Paid','VNPAY',3,2,1,40000,150),
            ('ADDON',@main,'Web','Paid','VNPAY',0,0,1,0,120),
            ('HOLD',@main,'Web','Draft',NULL,5,1,0,0,1),
            ('WAIT',@main,'Web','PendingPayment',NULL,6,1,1,10000,2),
            ('FAILED',@main,'Web','Cancelled',NULL,5,1,0,0,70),
            ('REVIEW',@main,'Web','Cancelled',NULL,6,1,0,0,69),
            ('RESOLVED',@main,'Web','Cancelled',NULL,7,1,0,0,180),
            ('LEGACY',@main,'Web','Paid','VietQR',10,1,0,0,300),
            ('PENDING',@main,'Web','Paid','VNPAY',7,1,0,0,200),
            ('APPROVED',@main,'Web','Paid','VNPAY',8,1,0,0,230),
            ('REJECTED',@main,'Web','Paid','VNPAY',9,1,0,0,240),
            ('EXPIRED',@past,'Web','Paid','VNPAY',2,1,0,0,1500),
            ('CHECK',@gate,'Web','Paid','VNPAY',1,1,0,0,280),
            ('RECONCILE',@incident,'Web','Paid','VNPAY',1,1,0,0,300),
            ('BALANCE',@incident,'Web','Paid','VNPAY',2,1,0,0,310),
            ('SETTLED',@incident,'Web','Paid','VNPAY',3,1,1,0,320);

        INSERT dbo.Orders(OrderCode,ShowtimeId,MemberId,CreatedByUserId,ShiftId,SalesChannel,Status,Subtotal,
            RewardDiscount,PaymentMethod,BankReference,CashReceived,CreatedAtUtc,PaidAtUtc,PaymentNeedsReview)
        SELECT 'SL18-'+v.code,v.showId,IIF(v.channel='Web',@member,NULL),IIF(v.channel='Web',@customer,@staff),
            IIF(v.channel='POS',s.ShiftId,NULL),v.channel,v.state,80000*v.qty+50000*v.combos,v.discount,v.method,
            CASE WHEN v.code='LEGACY' THEN 'WEB-SL18-LEGACY' WHEN v.method='VNPAY' THEN 'VNPAY-SBX-S18'+v.code
                WHEN v.method='VietQR' THEN 'DEMO-S18'+v.code END,
            IIF(v.method='Cash',100000,NULL),DATEADD(minute,-v.minutesAgo-1,@now),
            IIF(v.state='Paid',DATEADD(minute,-v.minutesAgo,@now),NULL),IIF(v.code='LEGACY',1,0)
        FROM @scenes v JOIN dbo.Shifts s ON s.ShiftCode=IIF(v.code='CASH','SL18-Reconciled','SL18-Open');

        DECLARE @seatLines TABLE(code varchar(16),orderId int,seatId int,seatCode varchar(16),PRIMARY KEY(code,seatId));
        INSERT @seatLines SELECT v.code,o.OrderId,c.SeatId,c.SeatCode
        FROM @scenes v JOIN dbo.Orders o ON o.OrderCode='SL18-'+v.code
        JOIN dbo.Showtimes s ON s.ShowtimeId=v.showId JOIN dbo.Seats c ON c.AuditoriumId=s.AuditoriumId
        WHERE c.RowNumber<=2 AND 8*(c.RowNumber-1)+c.ColumnNumber BETWEEN v.baseSeat AND v.baseSeat+v.qty-1;
        INSERT dbo.Tickets(TicketCode,OrderId,ShowtimeId,SeatId,MemberId,SeatCodeAtSale,SeatTypeAtSale,FacePrice,
            PosPointDiscount,IssuedAtUtc,CheckedInAtUtc,CheckedInByUserId)
        SELECT CONCAT('SL18-',v.code,'-',l.seatCode),o.OrderId,v.showId,l.seatId,o.MemberId,l.seatCode,'Standard',80000,
            IIF(l.seatCode='A3',v.discount,0),o.PaidAtUtc,IIF(v.code='CHECK',DATEADD(minute,-1,@now),NULL),IIF(v.code='CHECK',@staff,NULL)
        FROM @seatLines l JOIN @scenes v ON v.code=l.code JOIN dbo.Orders o ON o.OrderId=l.orderId WHERE o.Status='Paid';
        UPDATE s SET HeldByOrderId=l.orderId,HoldUntilUtc=DATEADD(minute,8,@now)
        FROM dbo.ShowtimeSeats s JOIN @seatLines l ON l.seatId=s.SeatId JOIN @scenes v ON v.code=l.code AND v.showId=s.ShowtimeId
        WHERE v.code IN ('HOLD','WAIT');

        INSERT dbo.OrderProducts(OrderId,ProductId,ProductNameAtSale,Quantity,UnitPrice,FulfilledAtUtc)
        SELECT o.OrderId,@combo,p.ProductName,v.combos,50000,IIF(v.code='QR',DATEADD(minute,2,o.PaidAtUtc),NULL)
        FROM @scenes v JOIN dbo.Orders o ON o.OrderCode='SL18-'+v.code JOIN dbo.Products p ON p.ProductId=@combo
        WHERE v.combos>0 AND o.Status='Paid';
        INSERT dbo.StockMovements(ProductId,OrderProductId,MovementType,QuantityDelta,Note,CreatedByUserId,CreatedAtUtc)
        SELECT p.ProductId,p.OrderProductId,'Sale',-p.Quantity,o.OrderCode,o.CreatedByUserId,o.PaidAtUtc
        FROM dbo.OrderProducts p JOIN dbo.Orders o ON o.OrderId=p.OrderId JOIN @scenes v ON o.OrderCode='SL18-'+v.code;

        INSERT dbo.PointTransactions(MemberId,EntryType,TierPointsDelta,SpendablePointsDelta,Note,CreatedByUserId,CreatedAtUtc)
        VALUES (@member,'Redeem',0,-40,N'Đổi quà: Voucher 40.000đ (Mã SL-18000001)',@customer,DATEADD(day,-3,@now)),
            (@member,'Redeem',0,-40,N'Đổi quà: Voucher 40.000đ (Mã SL-18000002)',@customer,DATEADD(day,-3,@now));
        INSERT dbo.CustomerVouchers(Code,MemberId,RewardCode,UsedByOrderId)
        VALUES ('SL-18000001',@member,'VOUCHER_40K',NULL),
            ('SL-18000002',@member,'VOUCHER_40K',(SELECT OrderId FROM dbo.Orders WHERE OrderCode='SL18-GROUP'));
        INSERT dbo.PointTransactions(MemberId,OrderId,EntryType,TierPointsDelta,SpendablePointsDelta,CreatedByUserId,CreatedAtUtc)
        SELECT @member,t.OrderId,'Earn',SUM(t.PaidAmount)/1000,SUM(t.PaidAmount)/1000,@customer,MAX(t.IssuedAtUtc)
        FROM dbo.Tickets t JOIN @seatLines l ON t.OrderId=l.orderId AND t.SeatId=l.seatId
        WHERE t.MemberId=@member AND l.code<>'LEGACY' GROUP BY t.OrderId;
        INSERT dbo.PointTransactions(MemberId,EntryType,TierPointsDelta,SpendablePointsDelta,Note,CreatedByUserId,CreatedAtUtc)
        VALUES (@member,'Redeem',0,-1000,N'Đổi một quyền vé mẫu',@staff,@now);
        DECLARE @rewardEntry int=SCOPE_IDENTITY();
        INSERT dbo.MemberRewards(MemberId,SourcePointTransactionId,RedeemedTierCode,GrantedAtUtc,ExpiresAtUtc)
        VALUES(@member,@rewardEntry,'Silver',@now,DATEADD(day,90,@now));
        -- Cấu trúc RequestJson/QuoteJson trùng DTO của checkout Web; add-on thuộc vé gốc.
        DECLARE @parent int=(SELECT OrderId FROM dbo.Orders WHERE OrderCode='SL18-GROUP');
        INSERT dbo.WebVnpayPayments(AttemptId,OrderId,AddOnOrderId,Purpose,State,Amount,CreatedAtUtc,ExpiresAtUtc,
            RequestJson,QuoteJson,GatewayReference,BookingVoucherCode,BookingPoints)
        SELECT NEWID(),IIF(v.code='ADDON',@parent,o.OrderId),IIF(v.code='ADDON',o.OrderId,NULL),
            IIF(v.code='ADDON','AddOn','Booking'),
            CASE v.code WHEN 'WAIT' THEN 'Waiting' WHEN 'FAILED' THEN 'Failed' WHEN 'REVIEW' THEN 'Review'
                WHEN 'RESOLVED' THEN 'Resolved' ELSE 'Paid' END,
            o.TotalAmount,o.CreatedAtUtc,DATEADD(minute,10,o.CreatedAtUtc),
            CASE WHEN v.code='ADDON' THEN (SELECT @parent OrderId, JSON_QUERY(j.choices) Combos FOR JSON PATH,WITHOUT_ARRAY_WRAPPER)
            ELSE (SELECT o.OrderId,'VNPAY' PaymentMethod,CAST(IIF(v.code='WAIT',1,0) AS bit) UsePoints,JSON_QUERY(j.choices) Combos,
                j.voucher VoucherCode,CAST(0 AS bit) UseFreeTicket FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES) END,
            CASE WHEN v.code='ADDON' THEN j.products ELSE
                (SELECT JSON_QUERY(j.seats) Seats,JSON_QUERY(j.products) Combos,IIF(v.code='WAIT',100,0) Points,v.discount Discount,
                    j.voucher Voucher,CAST(NULL AS int) MemberRewardId,IIF(v.code='WAIT',v.discount,0) PointDiscount,0 ProductDiscount
                 FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES) END,
            CASE WHEN v.state='Paid' OR v.code IN ('REVIEW','RESOLVED') THEN 'S18'+v.code END,j.voucher,IIF(v.code='WAIT',100,0)
        FROM @scenes v JOIN dbo.Orders o ON o.OrderCode='SL18-'+v.code
        CROSS APPLY (SELECT
            (SELECT l.seatId [Key],80000 [Value] FROM @seatLines l WHERE l.code=v.code ORDER BY l.seatId FOR JSON PATH) seats,
            (SELECT @combo ProductId,v.combos Quantity WHERE v.combos>0 FOR JSON PATH) choices,
            (SELECT @combo ProductId,v.combos Quantity,50000 UnitPrice WHERE v.combos>0 FOR JSON PATH) products,
            IIF(v.code='GROUP','SL-18000002',NULL) voucher) j
        WHERE v.channel='Web' AND v.code NOT IN ('HOLD','LEGACY');
        INSERT dbo.WebStockReservations(AttemptId,ProductId,Quantity)
        SELECT p.AttemptId,@combo,1 FROM dbo.WebVnpayPayments p JOIN dbo.Orders o ON o.OrderId=p.OrderId
        WHERE o.OrderCode='SL18-WAIT';
        INSERT dbo.AuditLogs(ActorUserId,ActionCode,EntityType,EntityKey,DetailsJson,OccurredAtUtc)
        SELECT @manager,'VnpayReconciled','VnpayPayment',LOWER(REPLACE(CONVERT(char(36),p.AttemptId),'-','')),
            N'{"Refunded":true,"Reference":"SL18-RECON-01","Note":"Đã đối chiếu khoản hoàn mẫu."}',DATEADD(minute,30,p.CreatedAtUtc)
        FROM dbo.WebVnpayPayments p JOIN dbo.Orders o ON o.OrderId=p.OrderId WHERE o.OrderCode='SL18-RESOLVED';

        INSERT dbo.PosDemoPayments(OrderId,AttemptId,ExpiresAtUtc,Amount,SeatsJson,Cancelled)
        SELECT o.OrderId,NEWID(),DATEADD(minute,10,o.CreatedAtUtc),o.TotalAmount,
            (SELECT l.seatId SeatId,80000 ExpectedPrice,'Standard' ExpectedSeatType
             FROM @seatLines l WHERE l.orderId=o.OrderId FOR JSON PATH),0
        FROM dbo.Orders o WHERE o.OrderCode='SL18-QR';
        INSERT dbo.PosVnpayPayments(OrderId,AttemptId,CreatedAtUtc,ExpiresAtUtc,Amount,SeatsJson,State,GatewayReference)
        SELECT o.OrderId,NEWID(),o.CreatedAtUtc,DATEADD(minute,10,o.CreatedAtUtc),o.TotalAmount,
            (SELECT l.seatId SeatId,80000 ExpectedPrice,'Standard' ExpectedSeatType
             FROM @seatLines l WHERE l.orderId=o.OrderId FOR JSON PATH),'Paid','S18POSBANK'
        FROM dbo.Orders o WHERE o.OrderCode='SL18-POSBANK';

        INSERT dbo.TicketScanLogs(GateShowtimeId,TicketId,EmployeeUserId,ScanInput,ResultCode,ScannedAtUtc)
        SELECT IIF(v.result='WrongShowtime',@main,@gate),t.TicketId,@staff,t.TicketCode,v.result,DATEADD(second,v.secondsAgo,@now)
        FROM dbo.Tickets t CROSS JOIN (VALUES('NotInWindow',-3600),('WrongShowtime',-90),('Valid',-61),
            ('Admitted',-60),('AlreadyUsed',-30)) v(result,secondsAgo)
        WHERE t.TicketCode='SL18-CHECK-A1';
        INSERT dbo.TicketScanLogs(GateShowtimeId,EmployeeUserId,ScanInput,ResultCode,ScannedAtUtc)
        VALUES(@gate,@staff,'SL18-UNKNOWN','NotFound',@now);

        -- Chỉ chuyển hóa đơn sang Refunded sau khi ghi nhận khoản chi cuối cùng.
        DECLARE @refunds TABLE(code varchar(16),state varchar(16),incident bit,installment bit);
        INSERT @refunds VALUES ('PENDING','Pending',0,0),('APPROVED','Approved',0,0),('REJECTED','Rejected',0,0),
            ('EXPIRED','Expired',0,0),('RECONCILE','Approved',1,0),('BALANCE','Refunded',1,1),('SETTLED','Refunded',1,1);
        INSERT dbo.RefundRequests(RequestCode,OrderId,RequestedByUserId,RequestedAtUtc,Reason,Status,
            ApprovedOrRejectedByUserId,ReviewedAtUtc,ReviewNote,PaidOrderAmount,RefundFee,IsDisruption,DisruptedByUserId,
            IsRecordedInstallment,RefundMethod,BankRefundReference,ProcessedByUserId,ProcessedAtUtc)
        SELECT 'SL18-R-'+v.code,o.OrderId,@customer,DATEADD(minute,1,o.PaidAtUtc),N'Khách gửi yêu cầu hoàn vé.',
            v.state,IIF(v.state IN ('Pending','Expired'),NULL,@manager),
            IIF(v.state IN ('Pending','Expired'),NULL,DATEADD(minute,4,o.PaidAtUtc)),
            IIF(v.state='Rejected',N'Khách xác nhận tiếp tục sử dụng vé.',NULL),
            o.TotalAmount,10000,v.incident,IIF(v.incident=1,@manager,NULL),v.installment,
            IIF(v.installment=1,'VNPAY',NULL),IIF(v.installment=1,'SL18-PAYOUT1-'+v.code,NULL),
            IIF(v.installment=1,@staff,NULL),IIF(v.installment=1,DATEADD(minute,-280,@now),NULL)
        FROM @refunds v JOIN dbo.Orders o ON o.OrderCode='SL18-'+v.code;
        INSERT dbo.RefundRequests(RequestCode,OrderId,RequestedByUserId,RequestedAtUtc,Reason,Status,
            ApprovedOrRejectedByUserId,ReviewedAtUtc,PaidOrderAmount,RefundFee,IsDisruption,PriorRefundRequestId,PriorPaidAmount,
            RefundMethod,BankRefundReference,ProcessedByUserId,ProcessedAtUtc)
        SELECT 'SL18-DIFF-'+v.code,o.OrderId,@manager,prior.ProcessedAtUtc,N'Hoàn phần phí còn lại do hủy suất.',
            IIF(v.code='BALANCE','Pending','Refunded'),IIF(v.code='BALANCE',NULL,@admin),
            IIF(v.code='BALANCE',NULL,DATEADD(minute,3,prior.ProcessedAtUtc)),o.TotalAmount,0,1,prior.RefundRequestId,prior.RefundAmount,
            IIF(v.code='BALANCE',NULL,'VNPAY'),IIF(v.code='BALANCE',NULL,'SL18-PAYOUT2-SETTLED'),
            IIF(v.code='BALANCE',NULL,@staff),IIF(v.code='BALANCE',NULL,DATEADD(minute,5,prior.ProcessedAtUtc))
        FROM @refunds v JOIN dbo.Orders o ON o.OrderCode='SL18-'+v.code
        JOIN dbo.RefundRequests prior ON prior.OrderId=o.OrderId AND prior.IsRecordedInstallment=1;
        DECLARE @settled int=(SELECT OrderId FROM dbo.Orders WHERE OrderCode='SL18-SETTLED');
        UPDATE dbo.Orders SET Status='Refunded' WHERE OrderId=@settled;
        UPDATE t SET CancelledAtUtc=r.ProcessedAtUtc FROM dbo.Tickets t JOIN dbo.RefundRequests r ON r.OrderId=t.OrderId
        WHERE t.OrderId=@settled AND r.PriorRefundRequestId IS NOT NULL;
        INSERT dbo.StockMovements(ProductId,OrderProductId,MovementType,QuantityDelta,Note,CreatedByUserId,CreatedAtUtc)
        SELECT p.ProductId,p.OrderProductId,'Return',p.Quantity,r.RequestCode,@staff,r.ProcessedAtUtc
        FROM dbo.OrderProducts p JOIN dbo.RefundRequests r ON r.OrderId=p.OrderId
        WHERE p.OrderId=@settled AND r.PriorRefundRequestId IS NOT NULL;
        INSERT dbo.PointTransactions(MemberId,OrderId,EntryType,TierPointsDelta,SpendablePointsDelta,
            SourcePointTransactionId,Note,CreatedByUserId,CreatedAtUtc)
        SELECT e.MemberId,e.OrderId,'Reverse',-e.TierPointsDelta,-e.SpendablePointsDelta,e.PointTransactionId,
            r.RequestCode,@staff,r.ProcessedAtUtc FROM dbo.PointTransactions e JOIN dbo.RefundRequests r ON r.OrderId=e.OrderId
        WHERE e.OrderId=@settled AND e.EntryType='Earn' AND r.PriorRefundRequestId IS NOT NULL;
        INSERT dbo.AuditLogs(ActorUserId,ActionCode,EntityType,EntityKey,DetailsJson,OccurredAtUtc)
        SELECT @manager,'ShowtimeDisrupted','Showtime',CONVERT(varchar(20),@incident),
            (SELECT N'Máy chiếu gặp sự cố (mẫu)' reason FOR JSON PATH,WITHOUT_ARRAY_WRAPPER),
            DATEADD(minute,-295,@now);
        EXEC sys.sp_addextendedproperty @name=N'CinemaAllDemo18',@value=1;
    END;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

-- Dùng ID thật vừa sinh để Web có thể tra cứu đúng phim và đúng người viết.
DECLARE @viewer int=(SELECT UserAccountId FROM dbo.UserAccounts WHERE LoginName=N'sl18.linh'),
        @secondViewer int=(SELECT UserAccountId FROM dbo.UserAccounts WHERE LoginName=N'sl18.nam'),
        @matBiec int=(SELECT MovieId FROM dbo.Movies WHERE ContractNumber=N'SL18-MATBIEC'),
        @coco int=(SELECT MovieId FROM dbo.Movies WHERE ContractNumber=N'SL18-COCO');
DECLARE @community nvarchar(max)=N'{"FavoritesByUser":{},"ReviewsByMovie":{}}';
SET @community=JSON_MODIFY(@community,CONCAT('$.FavoritesByUser."',@viewer,'"'),
    JSON_QUERY(CONCAT('[',@matBiec,',',@coco,']')));
SET @community=JSON_MODIFY(@community,CONCAT('$.FavoritesByUser."',@secondViewer,'"'),
    JSON_QUERY(CONCAT('[',@matBiec,']')));
DECLARE @reviews TABLE(Id varchar(24),MovieId int,UserAccountId int,Rating int,Content nvarchar(300));
INSERT @reviews VALUES
    ('sl18-coco-linh',@coco,@viewer,5,N'Đoạn Miguel hát cùng bà khiến mình nhớ mãi.'),
    ('sl18-coco-nam',@coco,@secondViewer,4,N'Mình thích âm nhạc và màu sắc của phim.'),
    ('sl18-coco-repeat',@coco,@viewer,3,N'Khi xem lại, mình vẫn thích phần nhạc hơn phần mở đầu.'),
    ('sl18-matbiec-linh',@matBiec,@viewer,2,N'Cảnh làng quê đẹp nhưng nhịp phim hơi chậm với mình.'),
    ('sl18-matbiec-nam',@matBiec,@secondViewer,1,N'Cách kể chuyện của phim chưa hợp với mình.');
DECLARE @cocoReviews nvarchar(max), @matBiecReviews nvarchar(max);
SELECT @cocoReviews=(SELECT r.Id,r.MovieId,r.UserAccountId,u.DisplayName Author,r.Rating,r.Content,
    CONVERT(char(10),DATEADD(hour,7,u.CreatedAtUtc),103)+' '+CONVERT(char(5),DATEADD(hour,7,u.CreatedAtUtc),108) CreatedAt
    FROM @reviews r JOIN dbo.UserAccounts u ON u.UserAccountId=r.UserAccountId WHERE r.MovieId=@coco ORDER BY r.Id FOR JSON PATH),
       @matBiecReviews=(SELECT r.Id,r.MovieId,r.UserAccountId,u.DisplayName Author,r.Rating,r.Content,
    CONVERT(char(10),DATEADD(hour,7,u.CreatedAtUtc),103)+' '+CONVERT(char(5),DATEADD(hour,7,u.CreatedAtUtc),108) CreatedAt
    FROM @reviews r JOIN dbo.UserAccounts u ON u.UserAccountId=r.UserAccountId WHERE r.MovieId=@matBiec ORDER BY r.Id FOR JSON PATH);
SET @community=JSON_MODIFY(@community,CONCAT('$.ReviewsByMovie."',@coco,'"'),JSON_QUERY(@cocoReviews));
SET @community=JSON_MODIFY(@community,CONCAT('$.ReviewsByMovie."',@matBiec,'"'),JSON_QUERY(@matBiecReviews));
SELECT @community AS CustomerCommunityJson;
