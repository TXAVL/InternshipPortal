using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InternshipPortal.Web.Data;
using InternshipPortal.Web.Infrastructure;
using InternshipPortal.Web.Models;
using InternshipPortal.Web.Models.ViewModels;

namespace InternshipPortal.Web.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly ApplicationDbContext _context;

    public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
    {
        _logger = logger;
        _context = context;
    }

    // GET: / – Trang chủ giới thiệu (ai cũng xem được), số liệu lấy trực tiếp từ CSDL
    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;
        var model = new HomeViewModel
        {
            ApprovedCompanies = await _context.Companies.CountAsync(c => c.IsApproved),
            OpenJobs = await _context.JobPosts.CountAsync(j => j.IsActive && j.ExpireDate >= today),
            Students = await _context.StudentProfiles.CountAsync(),
            AcceptedStudents = await _context.Applications
                .Where(a => a.Status == ApplicationStatus.Accepted)
                .Select(a => a.StudentProfileId).Distinct().CountAsync(),
            LatestJobs = await _context.JobPosts
                .Include(j => j.Company)
                .Where(j => j.IsActive && j.ExpireDate >= today && j.Company.IsApproved)
                .OrderByDescending(j => j.Id)
                .Take(8)
                .ToListAsync(),
            Partners = await _context.Companies
                .Where(c => c.IsApproved)
                .OrderBy(c => c.CompanyName)
                .Select(c => c.CompanyName)
                .Take(12)
                .ToListAsync()
        };

        var visibleReviews = _context.StudentReviews.Where(r => r.IsVisible);
        var counts = await visibleReviews.GroupBy(r => r.Rating)
            .Select(g => new { Rating = g.Key, Count = g.Count() })
            .ToListAsync();
        foreach (var c in counts.Where(c => c.Rating is >= 1 and <= 5))
        {
            model.RatingCounts[c.Rating - 1] = c.Count;
        }
        model.ReviewCount = model.RatingCounts.Sum();
        model.AverageRating = StudentReview.Average(model.RatingCounts);
        model.Reviews = await visibleReviews
            .Include(r => r.Application).ThenInclude(a => a.StudentProfile)
            .Include(r => r.Application).ThenInclude(a => a.JobPost).ThenInclude(j => j.Company)
            .OrderByDescending(r => r.CreatedAt)
            .Take(6)
            .ToListAsync();

        var open = _context.JobPosts.Where(j => j.IsActive && j.ExpireDate >= today && j.Company.IsApproved);
        model.ExpiringJobs = await open.Include(j => j.Company)
            .OrderBy(j => j.ExpireDate).Take(6).ToListAsync();
        model.Majors = (await open.GroupBy(j => j.Major)
                .Select(g => new { g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count).Take(8).ToListAsync())
            .Select(x => (x.Key, x.Count)).ToList();
        model.Locations = await _context.JobPosts.Select(j => j.Location).Distinct().OrderBy(l => l).ToListAsync();
        model.TopEmployers = (await _context.Companies.Where(c => c.IsApproved)
                .Select(c => new { c.Id, c.CompanyName, c.LogoPath, Jobs = c.JobPosts.Count(j => j.IsActive && j.ExpireDate >= today) })
                .OrderByDescending(c => c.Jobs).ThenBy(c => c.CompanyName).Take(6).ToListAsync())
            .Select(c => (c.Id, c.CompanyName, c.LogoPath, c.Jobs)).ToList();
        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    // Trang thông báo thân thiện cho 404 / 403 / lỗi khác (được UseStatusCodePagesWithReExecute gọi, mã trạng thái gốc vẫn giữ nguyên)
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Status(int code)
    {
        ViewBag.Code = code;
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
