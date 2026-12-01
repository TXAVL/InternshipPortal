using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using InternshipPortal.Web.Models;

namespace InternshipPortal.Web.Data;

public static class DbInitializer
{
    private const string DemoCompanyName = "Công ty TNHH Phần mềm ABC";
    private const string DemoHrUsername = "hr@abcsoft.example";

    // Tên cũ của công ty mẫu: DB tạo trước khi đổi tên sẽ được đổi sang tên mới (không tạo thêm công ty thứ hai)
    private const string LegacyCompanyName = "TXA Studio";
    private const string LegacyHrUsername = "hr@txastudio.click";
    private const string DefaultPassword = "123456";

    public static void Initialize(ApplicationDbContext context)
    {
        context.Database.EnsureCreated();

        // DB tạo từ Ngày 1 đã tồn tại nên EnsureCreated() không thêm bảng mới -> tự bổ sung bảng Ngày 2
        EnsureNewTables(context);

        SeedCompaniesAndJobs(context);
        RenameLegacyDemoCompany(context);
        SeedDemoSoftwareCompany(context);
        SeedAccounts(context);
        SeedEvaluation(context);
        SeedMoreCompanies(context);
        SeedCompletedStudents(context);
    }

    private static void SeedCompaniesAndJobs(ApplicationDbContext context)
    {
        if (context.Companies.Any())
        {
            return;
        }

        var fpt = new Company
        {
            CompanyName = "FPT Software",
            Address = "Khu Công nghệ cao Hòa Lạc, Thạch Thất, Hà Nội",
            Website = "https://fptsoftware.com",
            ContactEmail = "recruitment@fpt.com",
            IsApproved = true
        };

        var viettel = new Company
        {
            CompanyName = "Viettel Solutions",
            Address = "Số 1 Trần Hữu Dực, Mỹ Đình, Nam Từ Liêm, Hà Nội",
            Website = "https://viettelsolutions.vn",
            ContactEmail = "tuyendung@viettelsolutions.vn",
            IsApproved = true
        };

        context.Companies.AddRange(fpt, viettel);

        var jobPosts = new List<JobPost>
        {
            new()
            {
                Company = fpt,
                Title = "Thực tập sinh .NET / C# Backend",
                Major = "CNTT",
                Location = "Hà Nội",
                Description = "Tham gia nghiên cứu, phát triển và bảo trì các hệ thống phần mềm doanh nghiệp trên nền tảng .NET 8, ASP.NET Core MVC và Entity Framework Core.",
                Requirements = "Sinh viên năm 3, 4 hoặc mới tốt nghiệp chuyên ngành CNTT. Có kiến thức cơ bản về C#, OOP, SQL Server. Ham học hỏi và chủ động trong công việc.",
                SalaryRange = "3 - 5 triệu",
                Quantity = 5,
                ExpireDate = DateTime.Now.AddDays(30),
                IsActive = true
            },
            new()
            {
                Company = fpt,
                Title = "Thực tập sinh Lập trình Web Frontend (React / TypeScript)",
                Major = "CNTT",
                Location = "Hà Nội",
                Description = "Xây dựng các giao diện người dùng hiện đại, tích hợp RESTful API cho các giải pháp chuyển đổi số của khách hàng toàn cầu.",
                Requirements = "Nắm vững HTML, CSS, JavaScript/TypeScript. Có hiểu biết về React hoặc framework tương đương. Có tư duy thẩm mỹ và UI/UX tốt.",
                SalaryRange = "3 - 5 triệu",
                Quantity = 3,
                ExpireDate = DateTime.Now.AddDays(30),
                IsActive = true
            },
            new()
            {
                Company = viettel,
                Title = "Thực tập sinh Kỹ sư Dữ liệu (Data Engineer)",
                Major = "CNTT",
                Location = "Hà Nội",
                Description = "Hỗ trợ xây dựng, vận hành và tối ưu hóa các pipeline xử lý dữ liệu lớn (ETL), phục vụ hệ thống báo cáo và phân tích thông minh.",
                Requirements = "Nền tảng tốt về Python, SQL và cấu trúc dữ liệu - giải thuật. Hiểu biết căn bản về Database quan hệ và NoSQL là lợi thế.",
                SalaryRange = "4 - 6 triệu",
                Quantity = 2,
                ExpireDate = DateTime.Now.AddDays(30),
                IsActive = true
            }
        };

        context.JobPosts.AddRange(jobPosts);
        context.SaveChanges();
    }

    private static void EnsureNewTables(ApplicationDbContext context)
    {
        context.Database.ExecuteSqlRaw(@"
IF OBJECT_ID(N'[dbo].[WeeklyReports]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[WeeklyReports] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_WeeklyReports] PRIMARY KEY,
        [ApplicationId] INT NOT NULL,
        [WeekNumber] INT NOT NULL,
        [TasksDone] NVARCHAR(MAX) NOT NULL,
        [NextWeekPlan] NVARCHAR(MAX) NOT NULL,
        [MentorFeedback] NVARCHAR(MAX) NULL,
        [CompanyFeedback] NVARCHAR(MAX) NULL,
        [SubmittedAt] DATETIME2 NOT NULL,
        CONSTRAINT [FK_WeeklyReports_Applications_ApplicationId] FOREIGN KEY ([ApplicationId])
            REFERENCES [dbo].[Applications] ([Id]) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX [IX_WeeklyReports_ApplicationId_WeekNumber]
        ON [dbo].[WeeklyReports] ([ApplicationId], [WeekNumber]);
END

IF OBJECT_ID(N'[dbo].[WeeklyReports]', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.WeeklyReports', N'CompanyFeedback') IS NULL
    ALTER TABLE [dbo].[WeeklyReports] ADD [CompanyFeedback] NVARCHAR(MAX) NULL;

IF OBJECT_ID(N'[dbo].[UserAccounts]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[UserAccounts] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_UserAccounts] PRIMARY KEY,
        [Username] NVARCHAR(256) NOT NULL,
        [PasswordHash] NVARCHAR(MAX) NOT NULL,
        [FullName] NVARCHAR(MAX) NOT NULL,
        [Role] NVARCHAR(20) NOT NULL,
        [RelatedId] INT NULL
    );
    CREATE UNIQUE INDEX [IX_UserAccounts_Username] ON [dbo].[UserAccounts] ([Username]);
END

IF OBJECT_ID(N'[dbo].[Evaluations]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Evaluations] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Evaluations] PRIMARY KEY,
        [ApplicationId] INT NOT NULL,
        [CompanyScore] FLOAT NULL,
        [CompanyComment] NVARCHAR(MAX) NULL,
        [SchoolScore] FLOAT NULL,
        [SchoolComment] NVARCHAR(MAX) NULL,
        [FinalScore] FLOAT NULL,
        [EvaluatedAt] DATETIME2 NULL,
        CONSTRAINT [FK_Evaluations_Applications_ApplicationId] FOREIGN KEY ([ApplicationId])
            REFERENCES [dbo].[Applications] ([Id]) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX [IX_Evaluations_ApplicationId] ON [dbo].[Evaluations] ([ApplicationId]);
END

IF OBJECT_ID(N'[dbo].[Evaluations]', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.Evaluations', N'IsPublished') IS NULL
BEGIN
    ALTER TABLE [dbo].[Evaluations] ADD [IsPublished] BIT NOT NULL CONSTRAINT [DF_Evaluations_IsPublished] DEFAULT 0;
    ALTER TABLE [dbo].[Evaluations] ADD [PublishedAt] DATETIME2 NULL;
END

IF COL_LENGTH(N'dbo.Companies', N'LogoPath') IS NULL
BEGIN
    ALTER TABLE [dbo].[Companies] ADD [LogoPath] NVARCHAR(300) NULL;
END

IF OBJECT_ID(N'[dbo].[StudentReviews]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[StudentReviews] (
        [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_StudentReviews] PRIMARY KEY,
        [ApplicationId] INT NOT NULL,
        [Rating] INT NOT NULL,
        [Content] NVARCHAR(600) NOT NULL,
        [CreatedAt] DATETIME2 NOT NULL,
        [IsVisible] BIT NOT NULL CONSTRAINT [DF_StudentReviews_IsVisible] DEFAULT 1,
        CONSTRAINT [FK_StudentReviews_Applications_ApplicationId] FOREIGN KEY ([ApplicationId])
            REFERENCES [dbo].[Applications] ([Id]) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX [IX_StudentReviews_ApplicationId] ON [dbo].[StudentReviews] ([ApplicationId]);
END");
    }

    /// <summary>
    /// Thêm doanh nghiệp (hư cấu, domain .example) thuộc nhiều ngành và tỉnh thành, kèm vị trí thực tập.
    /// Chạy lại không tạo trùng: bỏ qua công ty đã có theo tên.
    /// </summary>
    private static void SeedMoreCompanies(ApplicationDbContext context)
    {
        var companies = new (string Name, string Address, string Domain, bool Approved, (string Title, string Major, string Location, string Salary, int Qty, int Days, string Desc, string Req)[] Jobs)[]
        {
            ("Công ty CP Thương mại điện tử Sao Việt", "Cầu Giấy, Hà Nội", "saoviet-shop.example", true, new[]
            {
                ("Thực tập sinh Digital Marketing", "Marketing", "Hà Nội", "4 - 6 triệu", 4, 25,
                    "Lên kế hoạch và chạy chiến dịch quảng cáo trên mạng xã hội, theo dõi chỉ số chuyển đổi của sàn thương mại điện tử.",
                    "Sinh viên năm 3, 4 ngành Marketing/QTKD. Biết dùng Canva, có tư duy số liệu, ưu tiên từng chạy quảng cáo."),
                ("Thực tập sinh Lập trình Mobile (Flutter)", "CNTT", "Hà Nội", "5 - 7 triệu", 3, 20,
                    "Phát triển ứng dụng mua sắm trên Android/iOS bằng Flutter, tích hợp API giỏ hàng và thanh toán.",
                    "Nắm vững Dart hoặc một ngôn ngữ hướng đối tượng, biết Git, có sản phẩm cá nhân là lợi thế.")
            }),
            ("Ngân hàng TMCP Phương Nam Số", "Quận 1, TP. Hồ Chí Minh", "phuongnamso-bank.example", true, new[]
            {
                ("Thực tập sinh Phân tích tín dụng", "Tài chính - Ngân hàng", "TP. Hồ Chí Minh", "5 - 7 triệu", 5, 30,
                    "Hỗ trợ thẩm định hồ sơ vay khách hàng cá nhân, tổng hợp báo cáo dư nợ và rủi ro tín dụng.",
                    "Sinh viên Tài chính - Ngân hàng, điểm trung bình từ 7,0. Thành thạo Excel, cẩn thận, trung thực."),
                ("Thực tập sinh Kế toán giao dịch", "Kế toán", "TP. Hồ Chí Minh", "4 - 6 triệu", 3, 6,
                    "Đối chiếu chứng từ giao dịch hằng ngày, hỗ trợ lập báo cáo quỹ tại chi nhánh.",
                    "Sinh viên Kế toán năm cuối, nắm chắc nguyên lý kế toán, biết dùng phần mềm kế toán.")
            }),
            ("Công ty TNHH Logistics Hải Âu", "Ngô Quyền, Hải Phòng", "haiau-logistics.example", true, new[]
            {
                ("Thực tập sinh Điều phối vận tải", "Logistics", "Hải Phòng", "4 - 5 triệu", 4, 28,
                    "Theo dõi lịch tàu, điều phối xe container, cập nhật trạng thái lô hàng trên hệ thống quản lý vận tải.",
                    "Sinh viên Logistics/Kinh tế vận tải, tiếng Anh đọc hiểu chứng từ, chịu được áp lực thời gian."),
                ("Thực tập sinh Chứng từ xuất nhập khẩu", "Logistics", "Hải Phòng", "4 - 5 triệu", 2, 5,
                    "Soạn và kiểm tra bộ chứng từ xuất nhập khẩu (B/L, Invoice, Packing List), làm việc với hải quan.",
                    "Hiểu Incoterms, tiếng Anh thương mại cơ bản, cẩn thận với số liệu.")
            }),
            ("Công ty CP Truyền thông Sáng Tạo Xanh", "Quận 3, TP. Hồ Chí Minh", "sangtaoxanh-media.example", true, new[]
            {
                ("Thực tập sinh Thiết kế đồ họa", "Thiết kế đồ họa", "TP. Hồ Chí Minh", "3 - 5 triệu", 3, 22,
                    "Thiết kế ấn phẩm truyền thông, banner mạng xã hội và bộ nhận diện cho khách hàng của agency.",
                    "Thành thạo Photoshop, Illustrator hoặc Figma. Gửi kèm portfolio khi ứng tuyển."),
                ("Thực tập sinh Content Marketing", "Marketing", "TP. Hồ Chí Minh", "3 - 5 triệu", 4, 18,
                    "Viết nội dung cho fanpage, website và kịch bản video ngắn theo kế hoạch truyền thông.",
                    "Viết tiếng Việt tốt, sáng tạo, nắm xu hướng mạng xã hội.")
            }),
            ("Công ty TNHH Điện tử Minh Quang", "KCN Quế Võ, Bắc Ninh", "minhquang-electronics.example", true, new[]
            {
                ("Thực tập sinh Kỹ thuật Điện tử", "Điện - Điện tử", "Bắc Ninh", "5 - 7 triệu", 6, 35,
                    "Hỗ trợ kỹ sư kiểm tra, hiệu chỉnh dây chuyền lắp ráp bo mạch; ghi nhận và phân tích lỗi sản phẩm.",
                    "Sinh viên Điện - Điện tử, đọc được sơ đồ mạch, biết dùng máy đo cơ bản. Có xe đưa đón."),
                ("Thực tập sinh Lập trình nhúng", "Điện - Điện tử", "Bắc Ninh", "6 - 8 triệu", 2, 26,
                    "Viết firmware cho vi điều khiển STM32, kiểm thử giao tiếp UART/I2C trên thiết bị thật.",
                    "Biết C, hiểu kiến trúc vi điều khiển; từng làm đồ án với Arduino/STM32 là lợi thế.")
            }),
            ("Công ty CP Du lịch Biển Xanh", "Sơn Trà, Đà Nẵng", "bienxanh-travel.example", true, new[]
            {
                ("Thực tập sinh Hướng dẫn viên tiếng Anh", "Ngôn ngữ Anh", "Đà Nẵng", "3 - 5 triệu", 5, 32,
                    "Đi tour cùng hướng dẫn viên chính, hỗ trợ khách quốc tế, giới thiệu điểm đến bằng tiếng Anh.",
                    "Tiếng Anh giao tiếp tốt (IELTS 6.0 hoặc tương đương), năng động, sức khỏe tốt."),
                ("Thực tập sinh Kinh doanh tour", "Quản trị kinh doanh", "Đà Nẵng", "3 - 5 triệu + hoa hồng", 3, 4,
                    "Tư vấn và chăm sóc khách đặt tour, phối hợp với khách sạn và nhà xe để chốt dịch vụ.",
                    "Giao tiếp tốt, thích ngành du lịch, biết dùng Excel và các kênh bán hàng online.")
            }),
            ("Công ty TNHH Kiểm toán An Tín", "Đống Đa, Hà Nội", "antin-audit.example", true, new[]
            {
                ("Thực tập sinh Kiểm toán", "Kế toán", "Hà Nội", "4 - 6 triệu", 6, 40,
                    "Tham gia đoàn kiểm toán báo cáo tài chính, kiểm tra chứng từ và lập giấy tờ làm việc.",
                    "Sinh viên Kế toán/Kiểm toán năm cuối, Excel tốt, sẵn sàng đi công tác ngắn ngày."),
                ("Thực tập sinh Tư vấn thuế", "Tài chính - Ngân hàng", "Hà Nội", "4 - 6 triệu", 2, 15,
                    "Hỗ trợ chuyên viên rà soát hồ sơ thuế doanh nghiệp, cập nhật văn bản pháp luật thuế mới.",
                    "Nắm kiến thức thuế TNDN, GTGT; cẩn thận, ham học hỏi.")
            }),
            ("Công ty CP Giáo dục EduNext", "Thanh Xuân, Hà Nội", "edunext.example", true, new[]
            {
                ("Thực tập sinh Kiểm thử phần mềm (QA)", "CNTT", "Hà Nội", "4 - 6 triệu", 3, 21,
                    "Viết test case, kiểm thử chức năng nền tảng học trực tuyến, báo lỗi và theo dõi trên Jira.",
                    "Hiểu quy trình phát triển phần mềm, tư duy logic tốt; biết SQL cơ bản là lợi thế."),
                ("Thực tập sinh Trợ giảng tiếng Anh", "Ngôn ngữ Anh", "Hà Nội", "3 - 4 triệu", 4, 12,
                    "Hỗ trợ giáo viên lớp tiếng Anh trẻ em, chấm bài và chăm sóc học viên.",
                    "Phát âm chuẩn, yêu trẻ, có thể làm buổi tối và cuối tuần."),
                ("Thực tập sinh Phân tích dữ liệu", "CNTT", "Hà Nội", "5 - 7 triệu", 2, 27,
                    "Làm sạch và phân tích dữ liệu học tập, xây dashboard theo dõi tiến độ học viên bằng Power BI.",
                    "Biết SQL, Excel nâng cao hoặc Python (pandas); có tư duy trình bày số liệu.")
            }),
            // Doanh nghiệp mới đăng ký, chờ Khoa duyệt (để demo chức năng duyệt doanh nghiệp)
            ("Công ty TNHH Nông sản Đồng Xanh", "Thủ Đức, TP. Hồ Chí Minh", "dongxanh-agri.example", false, new[]
            {
                ("Thực tập sinh Quản trị chuỗi cung ứng", "Quản trị kinh doanh", "TP. Hồ Chí Minh", "4 - 5 triệu", 2, 30,
                    "Theo dõi tồn kho, lập kế hoạch thu mua nông sản và giao hàng cho chuỗi cửa hàng.",
                    "Sinh viên QTKD/Logistics, Excel tốt, chủ động làm việc với nhà cung cấp.")
            })
        };

        foreach (var c in companies)
        {
            if (context.Companies.Any(x => x.CompanyName == c.Name))
            {
                continue;
            }

            var company = new Company
            {
                CompanyName = c.Name, Address = c.Address, Website = "https://" + c.Domain,
                ContactEmail = "tuyendung@" + c.Domain, IsApproved = c.Approved
            };
            context.Companies.Add(company);
            foreach (var j in c.Jobs)
            {
                context.JobPosts.Add(new JobPost
                {
                    Company = company, Title = j.Title, Major = j.Major, Location = j.Location,
                    SalaryRange = j.Salary, Quantity = j.Qty, ExpireDate = DateTime.Now.AddDays(j.Days),
                    Description = j.Desc, Requirements = j.Req, IsActive = true
                });
            }
        }
        context.SaveChanges();
    }

    /// <summary>
    /// 8 sinh viên mẫu đã HOÀN THÀNH kỳ thực tập (trúng tuyển, 4 báo cáo tuần, điểm đã công bố) kèm đánh giá
    /// về kỳ thực tập, để trang chủ có đánh giá thật từ CSDL. Tài khoản đăng nhập = mã SV, mật khẩu 123456.
    /// Chạy lại không tạo trùng (bỏ qua mã SV đã có).
    /// </summary>
    private static void SeedCompletedStudents(ApplicationDbContext context)
    {
        var jobs = context.JobPosts.OrderBy(j => j.Id).ToList();
        if (jobs.Count == 0)
        {
            return;
        }

        var hasher = new PasswordHasher<UserAccount>();
        var samples = new (string Code, string Name, string Major, int Job, double CompanyScore, double SchoolScore, int Rating, string Review, int DaysAgo)[]
        {
            ("sv2201", "Nguyễn Minh Anh", "Công nghệ thông tin", 0, 9.0, 8.5, 5,
                "Mình nộp CV, được mời phỏng vấn và nhận kết quả ngay trên cổng, không phải hỏi qua lại bằng email. Báo cáo tuần có nhận xét của mentor nên biết mình cần sửa gì.", 3),
            ("sv2202", "Trần Quốc Bảo", "Hệ thống thông tin", 2, 8.0, 7.5, 4,
                "Danh sách tin rõ ràng, lọc theo ngành nhanh. Phần nhật ký tuần giúp mình ghi lại công việc để cuối kỳ viết báo cáo dễ hơn nhiều.", 6),
            ("sv2203", "Lê Thu Hà", "Kỹ thuật phần mềm", 1, 9.5, 9.0, 5,
                "Giao diện dễ dùng trên điện thoại. Điểm cuối kỳ công bố minh bạch, có cả nhận xét của doanh nghiệp và Khoa.", 9),
            ("sv2204", "Phạm Đức Huy", "Công nghệ thông tin", 3, 7.5, 8.0, 4,
                "Doanh nghiệp phản hồi hồ sơ nhanh. Mong có thêm nhiều vị trí ngoài Hà Nội cho các bạn ở xa.", 12),
            ("sv2205", "Vũ Ngọc Lan", "Khoa học máy tính", 0, 8.5, 9.0, 5,
                "Được làm dự án thật cùng team, mentor nhận xét từng tuần ngay trên báo cáo. Kỳ thực tập rất đáng giá.", 15),
            ("sv2206", "Đỗ Hoàng Nam", "Hệ thống thông tin", 2, 6.5, 7.0, 3,
                "Hệ thống dùng ổn, nhưng mình mong có thông báo qua email khi trạng thái hồ sơ thay đổi để không phải vào kiểm tra thường xuyên.", 18),
            ("sv2207", "Hoàng Mai Linh", "Kỹ thuật phần mềm", 1, 9.0, 8.5, 5,
                "Từ lúc ứng tuyển đến khi có điểm đều theo dõi được trên một trang. Rất tiện cho cả sinh viên và thầy cô.", 21),
            ("sv2208", "Bùi Thanh Tùng", "Công nghệ thông tin", 3, 8.0, 8.0, 4,
                "Trình soạn báo cáo tuần có Markdown, chèn bảng và code dễ dàng. Phần tìm việc theo ngành rất hữu ích.", 25)
        };

        foreach (var s in samples)
        {
            if (context.StudentProfiles.Any(p => p.StudentCode == s.Code))
            {
                continue;
            }

            var job = jobs[s.Job % jobs.Count];
            var student = new StudentProfile
            {
                StudentCode = s.Code, FullName = s.Name, Major = s.Major,
                Email = s.Code + "@student.example", PhoneNumber = "0900000" + s.Code[^3..]
            };
            context.StudentProfiles.Add(student);
            context.SaveChanges();

            var account = new UserAccount { Username = s.Code, FullName = s.Name, Role = Roles.Student, RelatedId = student.Id };
            account.PasswordHash = hasher.HashPassword(account, DefaultPassword);
            context.UserAccounts.Add(account);

            var finishedAt = DateTime.Now.AddDays(-s.DaysAgo);
            var application = new Application
            {
                JobPostId = job.Id, StudentProfileId = student.Id,
                Status = ApplicationStatus.Accepted, AppliedAt = finishedAt.AddDays(-75)
            };
            context.Applications.Add(application);
            context.SaveChanges();

            for (var week = 1; week <= 4; week++)
            {
                context.WeeklyReports.Add(new WeeklyReport
                {
                    ApplicationId = application.Id, WeekNumber = week,
                    TasksDone = $"Tuần {week}: tham gia công việc của nhóm theo kế hoạch thực tập.",
                    NextWeekPlan = week < 4 ? "Tiếp tục nhiệm vụ được giao." : "Hoàn thiện báo cáo cuối kỳ.",
                    MentorFeedback = "Hoàn thành tốt nhiệm vụ tuần.",
                    SubmittedAt = finishedAt.AddDays(-7 * (5 - week))
                });
            }

            var evaluation = new Evaluation
            {
                ApplicationId = application.Id,
                CompanyScore = s.CompanyScore, CompanyComment = "Chủ động, hoàn thành đúng hạn các nhiệm vụ.",
                SchoolScore = s.SchoolScore, SchoolComment = "Báo cáo đầy đủ, trình bày rõ ràng.",
                EvaluatedAt = finishedAt, IsPublished = true, PublishedAt = finishedAt
            };
            evaluation.Recalculate();
            context.Evaluations.Add(evaluation);

            context.StudentReviews.Add(new StudentReview
            {
                ApplicationId = application.Id, Rating = s.Rating, Content = s.Review,
                CreatedAt = finishedAt.AddHours(3), IsVisible = true
            });
            context.SaveChanges();
        }
    }

    /// <summary>Đánh giá mẫu cho sinh viên "test": Doanh nghiệp đã chấm, để trống điểm Khoa để demo chấm điểm.</summary>
    private static void SeedEvaluation(ApplicationDbContext context)
    {
        var application = context.Applications
            .Where(a => a.StudentProfile.StudentCode == "test" && a.Status == ApplicationStatus.Accepted)
            .OrderBy(a => a.Id)
            .FirstOrDefault();
        if (application == null || context.Evaluations.Any(e => e.ApplicationId == application.Id))
        {
            return;
        }

        context.Evaluations.Add(new Evaluation
        {
            ApplicationId = application.Id,
            CompanyScore = 8.5,
            CompanyComment = "Thái độ tốt, nắm bắt nhanh quy trình dự án.",
            EvaluatedAt = DateTime.Now
        });
        context.SaveChanges();
    }

    /// <summary>DB cũ còn công ty mẫu "TXA Studio": đổi tên, website, email, tài khoản HR và các câu chữ mẫu sang tên mới.</summary>
    private static void RenameLegacyDemoCompany(ApplicationDbContext context)
    {
        var legacy = context.Companies.FirstOrDefault(c => c.CompanyName == LegacyCompanyName);
        if (legacy == null || context.Companies.Any(c => c.CompanyName == DemoCompanyName))
        {
            return;
        }

        legacy.CompanyName = DemoCompanyName;
        if (legacy.Website == "txastudio.click") legacy.Website = "abcsoft.example";
        if (legacy.ContactEmail == LegacyHrUsername) legacy.ContactEmail = DemoHrUsername;

        var hr = context.UserAccounts.FirstOrDefault(u => u.Username == LegacyHrUsername);
        if (hr != null && !context.UserAccounts.Any(u => u.Username == DemoHrUsername))
        {
            hr.Username = DemoHrUsername;
            hr.FullName = "HR Phần mềm ABC";
        }

        foreach (var job in context.JobPosts.Where(j => j.CompanyId == legacy.Id && j.Description != null && j.Description.Contains(LegacyCompanyName)))
        {
            job.Description = job.Description!.Replace(LegacyCompanyName, "Phần mềm ABC");
        }
        foreach (var r in context.WeeklyReports.Where(w => w.CompanyFeedback != null && w.CompanyFeedback.Contains(LegacyCompanyName)))
        {
            r.CompanyFeedback = r.CompanyFeedback!.Replace(LegacyCompanyName, "Phần mềm ABC");
        }

        context.SaveChanges();
    }

    /// <summary>Công ty mẫu "Công ty TNHH Phần mềm ABC" + tin tuyển dụng thực tập (idempotent, chạy được trên DB cũ).</summary>
    private static void SeedDemoSoftwareCompany(ApplicationDbContext context)
    {
        var txa = context.Companies.FirstOrDefault(c => c.CompanyName == DemoCompanyName);
        if (txa == null)
        {
            txa = new Company
            {
                CompanyName = DemoCompanyName,
                Address = "Hà Nội",
                Website = "abcsoft.example",
                ContactEmail = DemoHrUsername,
                IsApproved = true
            };
            context.Companies.Add(txa);
            context.SaveChanges();
        }

        if (!context.JobPosts.Any(j => j.CompanyId == txa.Id))
        {
            context.JobPosts.Add(new JobPost
            {
                CompanyId = txa.Id,
                Title = "Thực tập sinh Lập trình Web ASP.NET Core",
                Major = "CNTT",
                Location = "Hà Nội",
                Description = "Tham gia phát triển các dự án web nội bộ của Phần mềm ABC bằng ASP.NET Core MVC, EF Core và SQL Server dưới sự hướng dẫn của mentor.",
                Requirements = "Sinh viên năm 3, 4 chuyên ngành CNTT. Nắm C#, OOP, SQL cơ bản. Chủ động, biết làm việc nhóm với Git.",
                SalaryRange = "3 - 5 triệu",
                Quantity = 3,
                ExpireDate = DateTime.Now.AddDays(60),
                IsActive = true
            });
            context.SaveChanges();
        }
    }

    /// <summary>
    /// 3 tài khoản thật (mật khẩu chung "123456", đã băm bằng PasswordHasher):
    /// admin@tdu.vn (Admin), hr@abcsoft.example (Company), test (Student - đã Accepted + báo cáo Tuần 1).
    /// </summary>
    private static void SeedAccounts(ApplicationDbContext context)
    {
        var hasher = new PasswordHasher<UserAccount>();

        UserAccount NewAccount(string username, string fullName, string role, int? relatedId)
        {
            var account = new UserAccount { Username = username, FullName = fullName, Role = role, RelatedId = relatedId };
            account.PasswordHash = hasher.HashPassword(account, DefaultPassword);
            return account;
        }

        if (!context.UserAccounts.Any(u => u.Username == "admin@tdu.vn"))
        {
            context.UserAccounts.Add(NewAccount("admin@tdu.vn", "Ban Chủ Nhiệm Khoa", Roles.Admin, null));
        }

        var txa = context.Companies.FirstOrDefault(c => c.CompanyName == DemoCompanyName);
        if (txa != null && !context.UserAccounts.Any(u => u.Username == DemoHrUsername))
        {
            context.UserAccounts.Add(NewAccount(DemoHrUsername, "HR Phần mềm ABC", Roles.Company, txa.Id));
        }

        context.SaveChanges();

        if (txa == null || context.UserAccounts.Any(u => u.Username == "test"))
        {
            return;
        }

        var student = context.StudentProfiles.FirstOrDefault(s => s.StudentCode == "test");
        if (student == null)
        {
            student = new StudentProfile
            {
                StudentCode = "test",
                FullName = "Sinh Viên Test",
                Major = "CNTT",
                Email = "test@tdu.vn",
                PhoneNumber = "0900000000"
            };
            context.StudentProfiles.Add(student);
            context.SaveChanges();
        }

        var job = context.JobPosts.Where(j => j.CompanyId == txa.Id).OrderBy(j => j.Id).First();
        var application = context.Applications
            .FirstOrDefault(a => a.StudentProfileId == student.Id && a.JobPostId == job.Id);
        if (application == null)
        {
            application = new Application
            {
                JobPostId = job.Id,
                StudentProfileId = student.Id,
                AppliedAt = DateTime.Now.AddDays(-14),
                Status = ApplicationStatus.Accepted
            };
            context.Applications.Add(application);
            context.SaveChanges();
        }

        if (!context.WeeklyReports.Any(r => r.ApplicationId == application.Id && r.WeekNumber == 1))
        {
            context.WeeklyReports.Add(new WeeklyReport
            {
                ApplicationId = application.Id,
                WeekNumber = 1,
                TasksDone = "Cài đặt môi trường Visual Studio 2022, SQL Server, làm quen quy trình Git của nhóm. "
                          + "Hoàn thành bài onboarding: xây dựng CRUD đơn giản với ASP.NET Core MVC và EF Core.",
                NextWeekPlan = "Nhận task đầu tiên trong sprint, tìm hiểu Dependency Injection và viết unit test.",
                MentorFeedback = "Em hoàn thành bài onboarding đúng hạn, chủ động hỏi khi vướng. "
                               + "Tuần tới chú ý đặt tên biến rõ ràng và viết commit message theo quy ước của nhóm.",
                CompanyFeedback = "Mentor tại Phần mềm ABC: em làm quen quy trình nhanh, tuần sau bắt đầu nhận task thật trong sprint.",
                SubmittedAt = DateTime.Now.AddDays(-3)
            });
        }

        // Thêm báo cáo Tuần 2-4 (đã nộp từ các tuần trước) để đủ số tuần tối thiểu mặc định và demo chấm điểm được
        var older = new (int Week, int DaysAgo, string Tasks, string Plan)[]
        {
            (2, 10, "Nhận task đầu tiên: thêm bộ lọc tìm kiếm cho danh sách tin tuyển dụng, viết truy vấn LINQ.", "Hoàn thiện bộ lọc, tìm hiểu Dependency Injection."),
            (3, 17, "Hoàn thiện bộ lọc, refactor controller dùng DI, viết 5 unit test đầu tiên.", "Làm tính năng xuất Excel danh sách ứng viên."),
            (4, 24, "Làm tính năng xuất Excel bằng ClosedXML, review code cùng mentor và sửa theo góp ý.", "Tìm hiểu phân quyền theo vai trò.")
        };
        foreach (var o in older)
        {
            if (!context.WeeklyReports.Any(r => r.ApplicationId == application.Id && r.WeekNumber == o.Week))
            {
                context.WeeklyReports.Add(new WeeklyReport
                {
                    ApplicationId = application.Id,
                    WeekNumber = o.Week,
                    TasksDone = o.Tasks,
                    NextWeekPlan = o.Plan,
                    SubmittedAt = DateTime.Now.AddDays(-o.DaysAgo)
                });
            }
        }

        context.UserAccounts.Add(NewAccount("test", "Sinh Viên Test", Roles.Student, student.Id));
        context.SaveChanges();
    }
}
