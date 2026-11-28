// StudentsController — студенттер тізімі (CRUD).
// Қорғаныс СЕРВЕРДЕ: [Authorize] атрибуттары әрекет орындалмай тұрып тексеріледі.
//   - Index, Details: кез келген кірген пайдаланушы (Admin және Student).
//   - Create, Edit, Delete (GET және POST): тек Admin рөлі.
// View-дағы батырмаларды жасыру тек ыңғайлылық үшін; URL-ды қолмен терсе де сервер рұқсат бермейді.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentIdentityApp.Data;
using StudentIdentityApp.Models;

namespace StudentIdentityApp.Controllers;

// [Authorize] класс деңгейінде: барлық әрекеттер кіруді талап етеді.
// Кірмеген пайдаланушы автоматты түрде /Account/Login бетіне жіберіледі.
[Authorize]
public class StudentsController : Controller
{
    private readonly AppDbContext _db;

    public StudentsController(AppDbContext db)
    {
        _db = db;
    }

    // GET: /Students — барлық кірген пайдаланушыларға ашық
    public async Task<IActionResult> Index()
    {
        var students = await _db.Students.AsNoTracking()
            .OrderBy(s => s.Group).ThenBy(s => s.FullName)
            .ToListAsync();
        return View(students);
    }

    // GET: /Students/Details/5 — барлық кірген пайдаланушыларға ашық
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var student = await _db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (student == null) return NotFound();

        return View(student);
    }

    // ---------- Тек Admin ----------
    // [Authorize(Roles = "Admin")] — пайдаланушы кірген, бірақ Admin рөлі болмаса,
    // 403 қайтарылып, /Account/AccessDenied бетіне жіберіледі.

    [Authorize(Roles = "Admin")]
    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([Bind("FullName,Group,Email")] Student student)
    {
        if (!ModelState.IsValid) return View(student);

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
    public async Task<IActionResult> Edit(int id, [Bind("Id,FullName,Group,Email")] Student student)
    {
        if (id != student.Id) return NotFound();
        if (!ModelState.IsValid) return View(student);

        var existing = await _db.Students.FindAsync(id);
        if (existing == null) return NotFound();

        existing.FullName = student.FullName;
        existing.Group = student.Group;
        existing.Email = student.Email;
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

    // ActionName("Delete"): URL сол /Students/Delete/5, бірақ C# әдісінің атауы басқа
    // (GET және POST әдістерінің параметрлері бірдей болғандықтан).
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var student = await _db.Students.FindAsync(id);
        if (student != null)
        {
            _db.Students.Remove(student);
            await _db.SaveChangesAsync();
            TempData["Message"] = $"«{student.FullName}» жойылды.";
        }
        return RedirectToAction(nameof(Index));
    }
}
