using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InternshipPortal.Web.Data;
using InternshipPortal.Web.Infrastructure;
using InternshipPortal.Web.Models;

namespace InternshipPortal.Web.Controllers;

public class CompanyController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _env;

    public CompanyController(ApplicationDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    // GET: /Company
    public async Task<IActionResult> Index(string? search)
    {
        var query = _context.Companies
            .Include(c => c.JobPosts)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(c => c.CompanyName.ToLower().Contains(term) ||
                                     (c.Address != null && c.Address.ToLower().Contains(term)) ||
                                     (c.ContactEmail != null && c.ContactEmail.ToLower().Contains(term)));
        }

        var companies = await query
            .OrderByDescending(c => c.Id)
            .ToListAsync();

        ViewBag.SearchTerm = search;
        return View(companies);
    }

    // GET: /Company/Detail/5
    public async Task<IActionResult> Detail(int id)
    {
        var company = await _context.Companies
            .Include(c => c.JobPosts)
                .ThenInclude(j => j.Applications)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (company == null)
        {
            return NotFound();
        }

        return View(company);
    }

    // GET: /Company/Create
    [Authorize(Roles = Roles.Admin)]
    public IActionResult Create()
    {
        return View(new Company());
    }

    // POST: /Company/Create
    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Company company, IFormFile? logoFile)
    {
        ModelState.Remove("JobPosts");
        company.LogoPath = null; // chỉ nhận logo qua file tải lên, không nhận đường dẫn gõ tay

        if (ModelState.IsValid && logoFile != null)
        {
            var (path, error) = await LogoStorage.SaveAsync(logoFile, _env.WebRootPath);
            if (error != null) ModelState.AddModelError("logoFile", error);
            company.LogoPath = path;
        }

        if (ModelState.IsValid)
        {
            _context.Companies.Add(company);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Thêm doanh nghiệp '{company.CompanyName}' thành công!";
            return RedirectToAction(nameof(Detail), new { id = company.Id });
        }

        return View(company);
    }

    // GET: /Company/Edit/5
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var company = await _context.Companies.FindAsync(id);
        if (company == null)
        {
            return NotFound();
        }

        return View(company);
    }

    // POST: /Company/Edit/5
    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Company company, IFormFile? logoFile, bool removeLogo = false)
    {
        if (id != company.Id)
        {
            return BadRequest();
        }

        ModelState.Remove("JobPosts");

        // Logo hiện tại lấy từ CSDL (form không gửi đường dẫn logo)
        var oldLogo = await _context.Companies.Where(c => c.Id == id).Select(c => c.LogoPath).FirstOrDefaultAsync();
        company.LogoPath = removeLogo ? null : oldLogo;

        if (ModelState.IsValid && logoFile != null)
        {
            var (path, error) = await LogoStorage.SaveAsync(logoFile, _env.WebRootPath);
            if (error != null) ModelState.AddModelError("logoFile", error);
            else company.LogoPath = path;
        }

        if (ModelState.IsValid)
        {
            if (company.LogoPath != oldLogo) LogoStorage.Delete(oldLogo, _env.WebRootPath);
            try
            {
                _context.Update(company);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Cập nhật doanh nghiệp '{company.CompanyName}' thành công!";
                return RedirectToAction(nameof(Detail), new { id = company.Id });
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Companies.AnyAsync(c => c.Id == id))
                {
                    return NotFound();
                }
                throw;
            }
        }

        return View(company);
    }

    // POST: /Company/ToggleApproval/5
    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleApproval(int id)
    {
        var company = await _context.Companies.FindAsync(id);
        if (company == null)
        {
            return NotFound();
        }

        company.IsApproved = !company.IsApproved;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = company.IsApproved
            ? $"Đã phê duyệt hợp tác với doanh nghiệp '{company.CompanyName}'!"
            : $"Đã tạm ngừng phê duyệt doanh nghiệp '{company.CompanyName}'!";

        return RedirectToAction(nameof(Index));
    }
}

