# Sơ đồ cơ sở dữ liệu – InternshipDb

CSDL gồm 7 bảng, tạo bởi Entity Framework Core (`EnsureCreated`) trong `InternshipPortal.Web/Data/ApplicationDbContext.cs`. Sơ đồ dưới đây GitHub và VS Code (tiện ích Mermaid) hiển thị trực tiếp.

```mermaid
erDiagram
    Companies ||--o{ JobPosts : "đăng"
    JobPosts ||--o{ Applications : "nhận"
    StudentProfiles ||--o{ Applications : "nộp"
    Applications ||--o{ WeeklyReports : "có"
    Applications ||--o| Evaluations : "được chấm"
    Companies |o..o{ UserAccounts : "RelatedId (Company)"
    StudentProfiles |o..o| UserAccounts : "RelatedId (Student)"

    Companies {
        int Id PK
        nvarchar CompanyName "NOT NULL"
        nvarchar Address
        nvarchar Website
        nvarchar ContactEmail
        bit IsApproved "Khoa đã duyệt"
    }

    JobPosts {
        int Id PK
        int CompanyId FK
        nvarchar Title "NOT NULL"
        nvarchar Major
        nvarchar Location
        nvarchar Description
        nvarchar Requirements
        nvarchar SalaryRange
        int Quantity
        datetime2 ExpireDate
        bit IsActive
    }

    StudentProfiles {
        int Id PK
        nvarchar StudentCode "NOT NULL"
        nvarchar FullName "NOT NULL"
        nvarchar Major
        nvarchar Email
        nvarchar PhoneNumber
        nvarchar CVPath "đường dẫn file CV"
    }

    Applications {
        int Id PK
        int JobPostId FK
        int StudentProfileId FK
        datetime2 AppliedAt
        int Status "0 Pending, 1 Interview, 2 Accepted, 3 Rejected"
    }

    WeeklyReports {
        int Id PK
        int ApplicationId FK "UNIQUE cùng WeekNumber"
        int WeekNumber
        nvarchar TasksDone "NOT NULL"
        nvarchar NextWeekPlan
        nvarchar MentorFeedback "nhận xét của Khoa"
        nvarchar CompanyFeedback "nhận xét của doanh nghiệp"
        datetime2 SubmittedAt
    }

    Evaluations {
        int Id PK
        int ApplicationId FK "UNIQUE"
        float CompanyScore "trọng số 40%"
        nvarchar CompanyComment
        float SchoolScore "trọng số 60%"
        nvarchar SchoolComment
        float FinalScore
        datetime2 EvaluatedAt
        bit IsPublished
        datetime2 PublishedAt
    }

    UserAccounts {
        int Id PK
        nvarchar Username "UNIQUE, 256"
        nvarchar PasswordHash
        nvarchar FullName
        nvarchar Role "Admin, Company, Student"
        int RelatedId "CompanyId hoặc StudentProfileId"
    }
```

## Quan hệ

| Quan hệ | Kiểu | Ghi chú |
|---|---|---|
| Companies → JobPosts | 1 – n | Một doanh nghiệp đăng nhiều tin tuyển dụng |
| JobPosts → Applications | 1 – n | Một tin nhận nhiều hồ sơ |
| StudentProfiles → Applications | 1 – n | Một sinh viên nộp nhiều hồ sơ (bảng `Applications` là bảng nối n – n giữa sinh viên và tin) |
| Applications → WeeklyReports | 1 – n | Mỗi hồ sơ trúng tuyển có nhiều báo cáo tuần; cặp (`ApplicationId`, `WeekNumber`) là duy nhất; xóa hồ sơ thì xóa luôn báo cáo |
| Applications → Evaluations | 1 – 0..1 | Mỗi hồ sơ có tối đa 1 bản đánh giá cuối kỳ (`ApplicationId` duy nhất); xóa hồ sơ thì xóa luôn đánh giá |
| UserAccounts → Companies / StudentProfiles | liên kết mềm | `RelatedId` trỏ tới `Companies.Id` khi `Role = Company`, tới `StudentProfiles.Id` khi `Role = Student`, để trống với Admin. Không có khóa ngoại thật vì cột trỏ tới 2 bảng khác nhau tùy vai trò |

## Quy tắc nghiệp vụ gắn với dữ liệu

- `FinalScore = CompanyScore × 0,4 + SchoolScore × 0,6`, chỉ tính khi đủ cả 2 điểm. Sửa điểm sau khi công bố sẽ đặt lại `IsPublished = 0`.
- Tin còn nhận hồ sơ khi `IsActive = 1` và `ExpireDate` chưa qua ngày hôm nay.
- Cài đặt hệ thống (tên đơn vị, thông báo, số báo cáo tối thiểu...) không nằm trong CSDL mà trong file `App_Data/site-settings.json`.
