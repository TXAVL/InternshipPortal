using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InternshipPortal.Web.Data;
using InternshipPortal.Web.Infrastructure;
using InternshipPortal.Web.Models;
using InternshipPortal.Web.Models.ViewModels;

namespace InternshipPortal.Web.Controllers;

/// <summary>
/// Cổng Sinh Viên: tiến độ ứng tuyển và nhật ký thực tập của chính sinh viên đang đăng nhập
/// (lấy StudentProfileId từ claim "RelatedId", không nhận mã SV từ URL).
/// </summary>
[Authorize(Roles = Roles.Student)]
public class StudentPortalController : Controller
{
    private readonly ApplicationDbContext _context;

    public StudentPortalController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /StudentPortal
    public async Task<IActionResult> Index()
    {
        var studentId = User.GetRelatedId();
        var model = new StudentPortalViewModel();

        if (studentId == null)
        {
            return View(model);
        }

        model.Student = await _context.StudentProfiles.FirstOrDefaultAsync(s => s.Id == studentId.Value);
        if (model.Student != null)
        {
            model.Applications = await _context.Applications
                .Where(a => a.StudentProfileId == model.Student.Id)
                .Include(a => a.JobPost)
                    .ThenInclude(j => j.Company)
                .Include(a => a.WeeklyReports)
                .Include(a => a.Evaluation)
                .Include(a => a.Review)
                .OrderByDescending(a => a.Status == ApplicationStatus.Accepted)
                .ThenByDescending(a => a.AppliedAt)
                .ToListAsync();
        }

        return View(model);
    }

    // POST: /StudentPortal/SubmitReview – sinh viên đánh giá kỳ thực tập đã hoàn thành (gửi lại thì cập nhật)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitReview(int applicationId, int rating, string? content)
    {
        var studentId = User.GetRelatedId();
        var application = await _context.Applications
            .Include(a => a.Evaluation)
            .Include(a => a.Review)
            .FirstOrDefaultAsync(a => a.Id == applicationId);

        if (application == null)
        {
            return NotFound();
        }
        if (application.StudentProfileId != studentId)
        {
            return Forbid();
        }
        if (!StudentReview.CanReview(application))
        {
            TempData["ErrorMessage"] = "Chỉ đánh giá được sau khi hoàn thành kỳ thực tập (Khoa đã công bố điểm tổng kết).";
            return RedirectToAction(nameof(Index));
        }

        content = content?.Trim() ?? "";
        if (rating < 1 || rating > 5 || content.Length < 10 || content.Length > 600)
        {
            TempData["ErrorMessage"] = "Chọn từ 1 đến 5 sao và viết cảm nhận dài từ 10 đến 600 ký tự.";
            return Redirect(Url.Action(nameof(Index)) + "#app-" + applicationId);
        }

        if (application.Review == null)
        {
            _context.StudentReviews.Add(new StudentReview { ApplicationId = application.Id, Rating = rating, Content = content });
            TempData["SuccessMessage"] = "Cảm ơn bạn đã đánh giá kỳ thực tập!";
        }
        else
        {
            application.Review.Rating = rating;
            application.Review.Content = content;
            application.Review.CreatedAt = DateTime.Now;
            TempData["SuccessMessage"] = "Đã cập nhật đánh giá của bạn.";
        }
        await _context.SaveChangesAsync();
        return Redirect(Url.Action(nameof(Index)) + "#app-" + applicationId);
    }

    // POST: /StudentPortal/SubmitReport
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitReport(WeeklyReportInput input)
    {
        var studentId = User.GetRelatedId();

        var application = await _context.Applications
            .Include(a => a.WeeklyReports)
            .FirstOrDefaultAsync(a => a.Id == input.ApplicationId);

        if (application == null)
        {
            return NotFound();
        }

        if (application.StudentProfileId != studentId)
        {
            return Forbid();
        }

        if (application.Status != ApplicationStatus.Accepted)
        {
            TempData["ErrorMessage"] = "Chỉ đơn đã Trúng tuyển mới được nộp nhật ký thực tập.";
            return RedirectToAction(nameof(Index));
        }

        // Khoa đã công bố điểm cuối kỳ = kỳ thực tập đã kết thúc, không nộp thêm báo cáo tuần
        if (await _context.Evaluations.AnyAsync(e => e.ApplicationId == application.Id && e.IsPublished))
        {
            TempData["ErrorMessage"] = "Kỳ thực tập đã kết thúc (Khoa đã công bố điểm), không nộp thêm báo cáo tuần.";
            return RedirectToAction(nameof(Index));
        }

        // Mỗi tuần lịch chỉ được nộp 1 báo cáo cho mỗi đơn thực tập
        if (ReportWeek.HasSubmittedThisWeek(application))
        {
            TempData["WarningMessage"] = $"Bạn đã nộp báo cáo cho tuần này rồi. Báo cáo kế tiếp mở từ Thứ Hai {ReportWeek.NextWindowOpens():dd/MM/yyyy}.";
            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault() ?? "Nội dung báo cáo chưa hợp lệ.";
            return RedirectToAction(nameof(Index));
        }

        var nextWeek = application.WeeklyReports.Count == 0
            ? 1
            : application.WeeklyReports.Max(r => r.WeekNumber) + 1;

        _context.WeeklyReports.Add(new WeeklyReport
        {
            ApplicationId = application.Id,
            WeekNumber = nextWeek,
            TasksDone = input.TasksDone.Trim(),
            NextWeekPlan = input.NextWeekPlan?.Trim() ?? string.Empty,
            SubmittedAt = DateTime.Now
        });
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Bấm nộp 2 lần liên tiếp: chỉ mục duy nhất (ApplicationId, WeekNumber) chặn bản trùng
            TempData["WarningMessage"] = "Báo cáo này đã được nộp rồi.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = $"Đã nộp báo cáo Tuần {nextWeek}.";
        return RedirectToAction(nameof(Index));
    }
}
