using System.Net;
using InternshipPortal.Web.Models;

namespace InternshipPortal.Tests;

[Collection("app")]
public class StudentReviewTests
{
    private readonly TestApp _app;
    public StudentReviewTests(TestApp app) => _app = app;

    /// <summary>Sinh viên đã trúng tuyển; finished = true thì Khoa đã công bố điểm tổng kết (hoàn thành kỳ).</summary>
    private (int AppId, string Code) Student(bool finished)
    {
        var (appId, code, _) = _app.NewAcceptedStudent(_app.FptCompanyId, reports: 4);
        if (finished)
        {
            var ev = new Evaluation { ApplicationId = appId, CompanyScore = 8, SchoolScore = 9, IsPublished = true, PublishedAt = DateTime.Now };
            ev.Recalculate();
            _app.Db(db => db.Evaluations.Add(ev));
        }
        return (appId, code);
    }

    private static Dictionary<string, string> Review(int appId, int rating, string content) => new()
    {
        ["applicationId"] = appId.ToString(), ["rating"] = rating.ToString(), ["content"] = content
    };

    private int ReviewCount(int appId) => _app.Query(db => db.StudentReviews.Count(r => r.ApplicationId == appId));

    [Fact]
    public async Task Chua_hoan_thanh_ky_thi_khong_danh_gia_duoc()
    {
        var (appId, code) = Student(finished: false);
        var sv = await Client.As(_app, code);
        Assert.DoesNotContain("SubmitReview", await sv.HtmlAsync("/StudentPortal"));

        await sv.PostAsync("/StudentPortal/SubmitReview", Review(appId, 5, "Kỳ thực tập rất bổ ích"));
        Assert.Equal(0, ReviewCount(appId));
    }

    [Fact]
    public async Task Hoan_thanh_ky_thi_danh_gia_va_hien_tren_trang_chu_gui_lai_thi_cap_nhat()
    {
        var (appId, code) = Student(finished: true);
        var sv = await Client.As(_app, code);
        Assert.Contains("SubmitReview", await sv.HtmlAsync("/StudentPortal"));

        var marker = TestApp.Uniq("CamNhan");
        var r = await sv.PostAsync("/StudentPortal/SubmitReview", Review(appId, 4, "Mentor hướng dẫn kỹ " + marker));
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        Assert.Contains(marker, await (await Client.As(_app, null)).HtmlAsync("/"));

        // Gửi lại: vẫn 1 đánh giá, nội dung và số sao được cập nhật
        await sv.PostAsync("/StudentPortal/SubmitReview", Review(appId, 5, "Đã sửa lại " + marker));
        Assert.Equal(1, ReviewCount(appId));
        var review = _app.Query(db => db.StudentReviews.Single(x => x.ApplicationId == appId));
        Assert.Equal(5, review.Rating);
        Assert.StartsWith("Đã sửa lại", review.Content);
    }

    [Fact]
    public async Task Ket_thuc_ky_thi_khong_nop_them_bao_cao_tuan()
    {
        var (appId, code) = Student(finished: true);
        var sv = await Client.As(_app, code);
        Assert.DoesNotContain("SubmitReport", await sv.HtmlAsync("/StudentPortal"));

        await sv.PostAsync("/StudentPortal/SubmitReport", new Dictionary<string, string>
        {
            ["ApplicationId"] = appId.ToString(), ["TasksDone"] = "Cố nộp thêm sau khi có điểm", ["NextWeekPlan"] = ""
        });
        Assert.Equal(4, _app.Query(db => db.WeeklyReports.Count(w => w.ApplicationId == appId)));
    }

    [Theory]
    [InlineData(0, "Nội dung đủ dài rồi")]
    [InlineData(6, "Nội dung đủ dài rồi")]
    [InlineData(5, "ngắn")]
    public async Task So_sao_hoac_noi_dung_khong_hop_le_bi_tu_choi(int rating, string content)
    {
        var (appId, code) = Student(finished: true);
        await (await Client.As(_app, code)).PostAsync("/StudentPortal/SubmitReview", Review(appId, rating, content));
        Assert.Equal(0, ReviewCount(appId));
    }

    [Fact]
    public async Task Khong_danh_gia_ho_don_cua_sinh_vien_khac()
    {
        var (appId, _) = Student(finished: true);
        var (_, otherCode) = Student(finished: true);
        var r = await (await Client.As(_app, otherCode)).PostAsync("/StudentPortal/SubmitReview", Review(appId, 1, "Đánh giá hộ người khác"));
        Assert.True(Client.IsDenied(r));
        Assert.Equal(0, ReviewCount(appId));
    }

    [Fact]
    public async Task Admin_an_danh_gia_thi_mat_khoi_trang_chu()
    {
        var (appId, code) = Student(finished: true);
        var marker = TestApp.Uniq("SeBiAn");
        await (await Client.As(_app, code)).PostAsync("/StudentPortal/SubmitReview", Review(appId, 2, "Nội dung " + marker));
        var id = _app.Query(db => db.StudentReviews.Single(x => x.ApplicationId == appId).Id);

        // HR không có quyền ẩn
        Assert.True(Client.IsDenied(await (await Client.As(_app, Accounts.Hr)).PostAsync($"/Dashboard/ToggleReview/{id}")));

        await (await Client.As(_app, Accounts.Admin)).PostAsync($"/Dashboard/ToggleReview/{id}");
        Assert.False(_app.Query(db => db.StudentReviews.Single(x => x.Id == id).IsVisible));
        Assert.DoesNotContain(marker, await (await Client.As(_app, null)).HtmlAsync("/"));
    }
}
