using System.Net;
using InternshipPortal.Web.Models;

namespace InternshipPortal.Tests;

[Collection("app")]
public class CompanyLogoTests
{
    private readonly TestApp _app;
    public CompanyLogoTests(TestApp app) => _app = app;

    // Ảnh PNG 1x1 hợp lệ
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    private static Dictionary<string, string> Fields(int id, string name) => new()
    {
        ["Id"] = id.ToString(), ["CompanyName"] = name, ["IsApproved"] = "true"
    };

    [Fact]
    public async Task Admin_tai_logo_PNG_va_logo_hien_tren_trang_chu()
    {
        var (companyId, _) = _app.NewCompanyWithHr();
        var name = _app.Query(db => db.Companies.Single(c => c.Id == companyId).CompanyName);
        _app.NewJob(companyId);
        var admin = await Client.As(_app, Accounts.Admin);

        var r = await admin.PostFileAsync($"/Company/Edit/{companyId}", Fields(companyId, name), "logoFile", "logo.png", Png);
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);

        var logo = _app.Query(db => db.Companies.Single(c => c.Id == companyId).LogoPath);
        Assert.NotNull(logo);
        Assert.StartsWith("/uploads/logos/", logo);
        Assert.True(File.Exists(Path.Combine(_app.TempDir, "wwwroot", logo!.TrimStart('/').Replace('/', Path.DirectorySeparatorChar))));
        Assert.Contains(logo, await (await Client.As(_app, null)).HtmlAsync("/"));

        // Sửa thông tin mà không chọn file mới thì vẫn giữ logo cũ
        await admin.PostAsync($"/Company/Edit/{companyId}", Fields(companyId, name + " moi"));
        Assert.Equal(logo, _app.Query(db => db.Companies.Single(c => c.Id == companyId).LogoPath));

        // Tick "Xóa logo" thì logo bị gỡ
        var remove = Fields(companyId, name);
        remove["removeLogo"] = "true";
        await admin.PostAsync($"/Company/Edit/{companyId}", remove);
        Assert.Null(_app.Query(db => db.Companies.Single(c => c.Id == companyId).LogoPath));
    }

    [Theory]
    [InlineData("logo.png")]   // file text đổi đuôi .png
    [InlineData("logo.svg")]   // SVG có thể chứa script
    public async Task File_khong_phai_anh_that_bi_tu_choi(string fileName)
    {
        var (companyId, _) = _app.NewCompanyWithHr();
        var name = _app.Query(db => db.Companies.Single(c => c.Id == companyId).CompanyName);
        var admin = await Client.As(_app, Accounts.Admin);

        var bytes = System.Text.Encoding.UTF8.GetBytes("<svg xmlns='http://www.w3.org/2000/svg'><script>alert(1)</script></svg>");
        var r = await admin.PostFileAsync($"/Company/Edit/{companyId}", Fields(companyId, name), "logoFile", fileName, bytes);

        Assert.Equal(HttpStatusCode.OK, r.StatusCode); // form hiện lại kèm lỗi
        Assert.Null(_app.Query(db => db.Companies.Single(c => c.Id == companyId).LogoPath));
    }

    [Fact]
    public async Task HR_sua_duoc_ho_so_va_logo_cong_ty_minh_nhung_khong_tu_duyet()
    {
        var (companyId, hr) = _app.NewCompanyWithHr(approved: false);
        var client = await Client.As(_app, hr);

        // Menu "Hồ sơ công ty" đưa thẳng tới trang sửa công ty mình
        var my = await client.Http.GetAsync("/Company/MyCompany");
        Assert.Equal($"/Company/Edit/{companyId}", Client.Location(my));

        var fields = Fields(companyId, "Tên mới của HR");
        fields["Address"] = "Địa chỉ mới";
        fields["IsApproved"] = "true"; // cố tự duyệt công ty mình
        var r = await client.PostFileAsync($"/Company/Edit/{companyId}", fields, "logoFile", "logo.png", Png);
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);

        var c = _app.Query(db => db.Companies.Single(x => x.Id == companyId));
        Assert.Equal("Tên mới của HR", c.CompanyName);
        Assert.Equal("Địa chỉ mới", c.Address);
        Assert.NotNull(c.LogoPath);
        Assert.False(c.IsApproved); // trạng thái duyệt vẫn do Khoa quyết định
    }

    [Fact]
    public async Task HR_khong_sua_duoc_cong_ty_khac()
    {
        var (otherId, _) = _app.NewCompanyWithHr();
        var otherName = _app.Query(db => db.Companies.Single(c => c.Id == otherId).CompanyName);
        var (_, hr) = _app.NewCompanyWithHr();
        var client = await Client.As(_app, hr);

        Assert.True(Client.IsDenied(await client.Http.GetAsync($"/Company/Edit/{otherId}")));
        var r = await client.PostFileAsync($"/Company/Edit/{otherId}", Fields(otherId, "Bi doi trom"), "logoFile", "logo.png", Png);
        Assert.True(Client.IsDenied(r));
        var c = _app.Query(db => db.Companies.Single(x => x.Id == otherId));
        Assert.Equal(otherName, c.CompanyName);
        Assert.Null(c.LogoPath);
    }
}
