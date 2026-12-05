// StudentsController — студенттер тізімі (CRUD), іздеу, пагинация және аватар жүктеу.
// Қорғаныс СЕРВЕРДЕ: [Authorize] атрибуттары әрекет орындалмай тұрып тексеріледі.
//   - Index, Details: кез келген кірген пайдаланушы (Admin және Student).
//   - Create, Edit, Delete (GET және POST): тек Admin рөлі.
// View-дағы батырмаларды жасыру тек ыңғайлылық үшін; URL-ды қолмен терсе де сервер рұқсат бермейді.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentIdentityApp.Data;
using StudentIdentityApp.Models;
using StudentIdentityApp.Services;
using StudentIdentityApp.ViewModels;

namespace StudentIdentityApp.Controllers;

[Authorize]
public class StudentsController : Controller
{
    private const int PageSize = 5;

    private readonly AppDbContext _db;
    private readonly ImageUploadService _images;
    private readonly ILogger<StudentsController> _logger;

    public StudentsController(AppDbContext db, ImageUploadService images, ILogger<StudentsController> logger)
    {
        _db = db;
        _images = images;
        _logger = logger;
    }

    // GET: /Students?searchString=...&pageNumber=2
    public async Task<IActionResult> Index(string? searchString, int pageNumber = 1)
    {
        // AsNoTracking — тек оқу үшін: EF өзгерістерді бақыламайды, сұрау жеңілірек.
        var query = _db.Students.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            searchString = searchString.Trim();
            var term = searchString.ToLowerInvariant();

            // Аты, тегі және мамандығы бойынша бір жолмен іздеу.
            // KzLower → SQL-дегі kz_lower(): кириллицада да регистрге тәуелсіз.
            query = query.Where(s =>
                AppDbContext.KzLower(s.FirstName).Contains(term) ||
                AppDbContext.KzLower(s.LastName).Contains(term) ||
                AppDbContext.KzLower(s.Specialty).Contains(term));
        }

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));

        // Бет нөмірі 1-ден кем емес және соңғы беттен аспайды.
        pageNumber = Math.Clamp(pageNumber, 1, totalPages);

        // Skip алдында міндетті түрде тұрақты OrderBy: әйтпесе жазбалар беттерде қайталануы не жоғалуы мүмкін.
        var students = await query
            .OrderBy(s => s.Id)
            .Skip((pageNumber - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        var model = new StudentIndexViewModel
        {
            Students = students,
            SearchString = searchString,
            PageNumber = pageNumber,
            PageSize = PageSize,
            TotalCount = totalCount
        };
        return View(model);
    }

    // GET: /Students/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var student = await _db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (student == null) return NotFound();

        return View(student);
    }

    // ---------- Тек Admin ----------

    [Authorize(Roles = "Admin")]
    public IActionResult Create() => View(new Student());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(
        [Bind("FirstName,LastName,Specialty,Group,Email")] Student student, IFormFile? profileImage)
    {
        // Файл келсе, алдымен тексереміз. Қате болса ModelState-ке қосылады.
        if (profileImage != null)
        {
            var error = _images.Validate(profileImage);
            if (error != null)
            {
                ModelState.AddModelError("ProfileImage", error);
                _logger.LogWarning("Аватар қабылданбады ({File}): {Error}", profileImage.FileName, error);
            }
        }

        // Қате болса студент САҚТАЛМАЙДЫ, форма қайта көрсетіледі.
        if (!ModelState.IsValid) return View(student);

        if (profileImage != null)
            student.ProfileImagePath = await _images.SaveAsync(profileImage);

        _db.Students.Add(student);
        await _db.SaveChangesAsync();
        TempData["Message"] = $"«{student.FullName}» қосылды.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var student = await _db.Students.FindAsync(id);
        if (student == null) return NotFound();

        return View(student);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,FirstName,LastName,Specialty,Group,Email")] Student student, IFormFile? profileImage)
    {
        if (id != student.Id) return NotFound();

        var existing = await _db.Students.FindAsync(id);
        if (existing == null) return NotFound();

        if (profileImage != null)
        {
            var error = _images.Validate(profileImage);
            if (error != null)
            {
                ModelState.AddModelError("ProfileImage", error);
                _logger.LogWarning("Аватар қабылданбады ({File}): {Error}", profileImage.FileName, error);
            }
        }

        if (!ModelState.IsValid)
        {
            student.ProfileImagePath = existing.ProfileImagePath; // формада ағымдағы суретті көрсету үшін
            return View(student);
        }

        existing.FirstName = student.FirstName;
        existing.LastName = student.LastName;
        existing.Specialty = student.Specialty;
        existing.Group = student.Group;
        existing.Email = student.Email;

        if (profileImage != null)
        {
            var oldPath = existing.ProfileImagePath;
            existing.ProfileImagePath = await _images.SaveAsync(profileImage);
            _images.Delete(oldPath); // жаңасы сақталған соң ғана ескісін өшіреміз
        }

        await _db.SaveChangesAsync();
        TempData["Message"] = $"«{existing.FullName}» өзгертілді.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var student = await _db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (student == null) return NotFound();

        return View(student);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var student = await _db.Students.FindAsync(id);
        if (student != null)
        {
            var imagePath = student.ProfileImagePath;
            _db.Students.Remove(student);
            await _db.SaveChangesAsync();
            _images.Delete(imagePath); // студентпен бірге аватары да өшеді
            TempData["Message"] = $"«{student.FullName}» жойылды.";
        }
        return RedirectToAction(nameof(Index));
    }
}
