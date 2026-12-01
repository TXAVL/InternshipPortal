using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InternshipPortal.Web.Data;
using InternshipPortal.Web.Infrastructure;
using InternshipPortal.Web.Models;
using InternshipPortal.Web.Models.ViewModels;

namespace InternshipPortal.Web.Controllers;

/// <summary>
/// Dashboard thống kê dành cho Khoa / Admin. Mọi số liệu lấy trực tiếp từ CSDL.
/// </summary>
[Authorize(Roles = Roles.Admin)]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;

    public DashboardController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /Dashboard
    public async Task<IActionResult> Index()
    {
        var model = new DashboardViewModel
        {
            TotalCompanies = await _context.Companies.CountAsync(),
            ApprovedCompanies = await _context.Companies.CountAsync(c => c.IsApproved),
            TotalJobPosts = await _context.JobPosts.CountAsync(),
            ActiveJobPosts = await _context.JobPosts.CountAsync(j => j.IsActive),
            TotalApplications = await _context.Applications.CountAsync(),
            TotalStudentsApplied = await _context.Applications
                .Select(a => a.StudentProfileId).Distinct().CountAsync(),
            AcceptedStudents = await _context.Applications
                .Where(a => a.Status == ApplicationStatus.Accepted)
                .Select(a => a.StudentProfileId).Distinct().CountAsync(),
            StatusCounts = await _context.Applications
                .GroupBy(a => a.Status)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count),
            CompanyStats = await _context.Companies
                .Select(c => new CompanyStat
                {
                    CompanyId = c.Id,
                    CompanyName = c.CompanyName,
                    IsApproved = c.IsApproved,
                    JobPosts = c.JobPosts.Count,
                    Applications = c.JobPosts.SelectMany(j => j.Applications).Count(),
                    Accepted = c.JobPosts.SelectMany(j => j.Applications)
                        .Count(a => a.Status == ApplicationStatus.Accepted)
                })
                .OrderByDescending(c => c.Applications)
                .ThenBy(c => c.CompanyName)
                .ToListAsync(),
            ReportsAwaitingFeedback = await _context.WeeklyReports
                .CountAsync(r => (r.MentorFeedback == null || r.MentorFeedback == "") && (r.CompanyFeedback == null || r.CompanyFeedback == "")),
            RecentReports = await _context.WeeklyReports
                .Include(r => r.Application)
                    .ThenInclude(a => a.StudentProfile)
                .Include(r => r.Application)
                    .ThenInclude(a => a.JobPost)
                        .ThenInclude(j => j.Company)
                .OrderByDescending(r => r.SubmittedAt)
                .Take(5)
                .ToListAsync(),
            StudentReviews = await _context.StudentReviews
                .Include(r => r.Application).ThenInclude(a => a.StudentProfile)
                .Include(r => r.Application).ThenInclude(a => a.JobPost).ThenInclude(j => j.Company)
                .OrderByDescending(r => r.CreatedAt)
                .Take(10)
                .ToListAsync(),
            PendingApplications = await _context.Applications
                .Where(a => a.Status == ApplicationStatus.Pending)
                .Include(a => a.StudentProfile)
                .Include(a => a.JobPost)
                    .ThenInclude(j => j.Company)
                .OrderBy(a => a.AppliedAt)
                .Take(8)
                .ToListAsync()
        };

        return View(model);
    }

    // POST: /Dashboard/ToggleReview/5 – ẩn / hiện đánh giá của sinh viên trên trang chủ
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleReview(int id)
    {
        var review = await _context.StudentReviews.FindAsync(id);
        if (review == null)
        {
            return NotFound();
        }
        review.IsVisible = !review.IsVisible;
        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = review.IsVisible ? "Đã hiện đánh giá trên trang chủ." : "Đã ẩn đánh giá khỏi trang chủ.";
        return Redirect(Url.Action(nameof(Index)) + "#danh-gia-sv");
    }

    // POST: /Dashboard/ResetDemoData
    // Xóa sạch dữ liệu rồi nạp lại bộ dữ liệu mẫu ban đầu (tiện cho demo / bảo vệ).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetDemoData()
    {
        // Xóa theo thứ tự con trước, cha sau để không vướng khóa ngoại
        await _context.StudentReviews.ExecuteDeleteAsync();
        await _context.Evaluations.ExecuteDeleteAsync();
        await _context.WeeklyReports.ExecuteDeleteAsync();
        await _context.Applications.ExecuteDeleteAsync();
        await _context.JobPosts.ExecuteDeleteAsync();
        await _context.Companies.ExecuteDeleteAsync();
        await _context.StudentProfiles.ExecuteDeleteAsync();
        await _context.UserAccounts.ExecuteDeleteAsync();

        _context.ChangeTracker.Clear();
        DbInitializer.Initialize(_context);

        TempData["SuccessMessage"] = "Đã khôi phục dữ liệu mẫu ban đầu.";
        return RedirectToAction(nameof(Index));
    }
}
