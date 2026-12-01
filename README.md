# 🎓 InternshipPortal - Cổng Thông Tin Thực Tập Doanh Nghiệp

Web ASP.NET Core MVC trên **.NET 8 (LTS)**, dùng **Entity Framework Core + SQL Server** và xuất Excel bằng **ClosedXML**. Chạy được với **Visual Studio 2022** và **SQL Server 2019 / 2022 Express** (hoặc LocalDB).

---

## 🚀 Chạy dự án

### 1. Cấu hình CSDL (`appsettings.json`)
`appsettings.json` nằm trong `.gitignore` để mỗi người giữ chuỗi kết nối riêng. Clone về máy mới thì copy `InternshipPortal.Web/appsettings.example.json` thành `appsettings.json` rồi sửa tên máy chủ SQL:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.\\SQLEXPRESS;Database=InternshipDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true",
  "LocalDbConnection": "Server=(localdb)\\mssqllocaldb;Database=InternshipDb;Trusted_Connection=True;MultipleActiveResultSets=true"
}
```

> `TrustServerCertificate=True` tránh lỗi chứng chỉ SSL trên SQL Server bản mới. Dùng LocalDB thì đổi `DefaultConnection` sang chuỗi `LocalDbConnection`.

### 2. Chạy
Bấm **F5** trong Visual Studio, hoặc:

```powershell
dotnet run --project InternshipPortal.Web
```

Lần chạy đầu, ứng dụng tự tạo database `InternshipDb` cùng toàn bộ bảng và nạp dữ liệu mẫu. DB cũ của các phiên bản trước được tự bổ sung bảng/cột mới, không cần xóa đi tạo lại.

### 3. Tài khoản mẫu (mật khẩu chung `123456`)

| Vai trò | Tài khoản | Ghi chú |
|---|---|---|
| Admin (Khoa) | `admin@tdu.vn` | Tổng quan, duyệt doanh nghiệp, công bố điểm, cài đặt hệ thống |
| Doanh nghiệp | `hr@abcsoft.example` | HR của "Công ty TNHH Phần mềm ABC" (tài khoản cũ `hr@txastudio.click` được tự đổi tên) |
| Sinh viên | `test` | Đã trúng tuyển, có 4 báo cáo tuần, điểm doanh nghiệp 8,5 chưa công bố |
| Sinh viên | `sv2201` … `sv2208` | 8 sinh viên đã hoàn thành kỳ thực tập: điểm đã công bố, mỗi người 1 đánh giá hiện trên trang chủ |

Dữ liệu mẫu gồm 12 doanh nghiệp (FPT Software, Viettel Solutions và 10 công ty hư cấu dùng domain `.example`, trong đó 1 công ty đang chờ Khoa duyệt) với 22 vị trí thực tập thuộc 9 ngành (CNTT, Marketing, Kế toán, Tài chính - Ngân hàng, Logistics, Thiết kế đồ họa, Điện - Điện tử, Ngôn ngữ Anh, Quản trị kinh doanh) ở Hà Nội, TP. Hồ Chí Minh, Đà Nẵng, Hải Phòng và Bắc Ninh. Admin có thể bấm **Khôi phục dữ liệu mẫu** trên trang Tổng quan để xóa hết và nạp lại (không hoàn tác được).

---

## ✨ Chức năng chính

- **Sinh viên**: xem và lọc tin tuyển dụng, nộp hồ sơ kèm CV, theo dõi trạng thái, nộp báo cáo thực tập mỗi tuần (soạn bằng TXAEditor), xem điểm khi Khoa đã công bố.
- **Doanh nghiệp**: đăng tin, duyệt hồ sơ ứng tuyển vào tin của công ty mình, xem nhanh CV, nhận xét báo cáo tuần, chấm điểm cuối kỳ.
- **Admin (Khoa)**:
  - Trang **Tổng quan**: 4 thẻ thống kê bấm được, **duyệt nhanh hồ sơ chờ** (Mời PV / Trúng tuyển / Từ chối), thống kê theo doanh nghiệp, báo cáo mới nộp.
  - Duyệt doanh nghiệp, xuất Excel hồ sơ kèm điểm, công bố điểm (sửa điểm sau khi công bố sẽ tự hủy công bố).
  - **Cài đặt hệ thống**: tên đơn vị (hiện trên trang đăng nhập và đầu trang), cho phép sinh viên tự đăng ký, thông báo toàn hệ thống, số báo cáo tuần tối thiểu trước khi chấm điểm.
- **Giao diện**: 15 theme + theme Tết (pháo hoa bật/tắt được) trong bảng cài đặt nổi, hộp thoại/thông báo/tooltip riêng (TXA UI), dùng được trên điện thoại và máy tính.

---

## 📁 Cấu trúc thư mục

- `InternshipPortal.Web/Controllers`: Account, Job, Application, Company, Report, Evaluation, Dashboard, Settings, StudentPortal.
- `InternshipPortal.Web/Views`: giao diện Razor theo từng controller, bố cục chung ở `Shared/_Layout.cshtml`.
- `InternshipPortal.Web/Data/DbInitializer.cs`: tạo CSDL, bổ sung bảng/cột mới cho DB cũ và nạp dữ liệu mẫu.
- `InternshipPortal.Web/wwwroot`: CSS (biến theme), TXAEditor, TXA UI.
- `InternshipPortal.Tests`: bộ test tự động.

---

## 🧪 Chạy test tự động

Bộ test xUnit (141 test) chạy ứng dụng thật trên **một database tạm riêng**, tạo mới mỗi lần chạy và tự xóa khi xong. Test không đụng vào dữ liệu thật của `InternshipDb`, thư mục `uploads` hay cài đặt hệ thống.

```powershell
dotnet test InternshipPortal.Tests
```

- Cần có `InternshipPortal.Web/appsettings.json`. Test lấy chuỗi kết nối từ file này và chỉ đổi tên database. Muốn dùng máy chủ khác, đặt biến môi trường `TEST_SQL_CONNECTION`.
- Nội dung kiểm tra: phân quyền 3 vai trò và truy cập chéo giữa các công ty, đăng ký/đăng nhập, tin tuyển dụng, nộp hồ sơ và upload CV, duyệt hồ sơ (cả duyệt nhanh trên Tổng quan), nhật ký tuần, đánh giá và công bố điểm, xuất Excel, cài đặt hệ thống, khôi phục dữ liệu mẫu, cùng các test logic thuần.
- Phần JavaScript (TXAEditor, bộ lọc XSS, TXA UI, theme) chưa có test tự động, cần kiểm tra tay trên trình duyệt.
