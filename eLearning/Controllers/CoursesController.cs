using eLearning.Data;
using eLearning.Models;
using eLearning.Services;
using eLearning.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eLearning.Controllers;

public class CoursesController(ApplicationDbContext db, Curriculum curriculum) : PlatformController
{
    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> Index(string? search, int? categoryId, CourseLevel? level, int page = 1)
    {
        var query = curriculum.Courses.AsNoTracking().Where(c => c.Status == CourseStatus.Published);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(c => c.Title.ToLower().Contains(term) || c.Description.ToLower().Contains(term));
        }
        if (categoryId != null) query = query.Where(c => c.CategoryId == categoryId);
        if (level != null) query = query.Where(c => c.Level == level);
        var total = await query.CountAsync();
        page = Math.Clamp(page, 1, Math.Max(1, (total + 8) / 9));
        var courses = await query.OrderByDescending(c => c.Id).Skip(9 * (page - 1)).Take(9).ToListAsync();
        return View(new CourseListViewModel(courses, await db.Categories.OrderBy(c => c.Name).ToListAsync(),
            search, categoryId, level, page, total, User.Identity!.IsAuthenticated
                ? await db.StudyRecords.Where(r => r.UserId == UserId && r.Saved).Select(r => r.CourseId).ToHashSetAsync()
                : []));
    }

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var course = await curriculum.Courses.SingleOrDefaultAsync(c => c.Id == id && c.Status == CourseStatus.Published);
        if (course == null) return NotFound();
        var enrolled = User.Identity!.IsAuthenticated && await db.Enrollments.AnyAsync(e =>
            e.UserId == UserId && e.CourseId == id && e.Status != EnrollmentStatus.Cancelled);
        var reviews = await db.Reviews.Include(r => r.User).Where(r => r.CourseId == id)
            .OrderByDescending(r => r.CreatedAt).ToListAsync();
        var saved = User.Identity.IsAuthenticated && await db.StudyRecords.AnyAsync(r =>
            r.UserId == UserId && r.CourseId == id && r.Saved);
        var related = await db.Courses.Include(c => c.Category)
            .Where(c => c.Id != id && c.Status == CourseStatus.Published &&
                (c.CategoryId == course.CategoryId || c.Level == course.Level))
            .OrderByDescending(c => c.CategoryId == course.CategoryId).ThenByDescending(c => c.Id).Take(3).ToListAsync();
        return View(new CourseDetailsViewModel(await curriculum.LoadAsync(course), enrolled, reviews, saved, related));
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> Save(int id, bool save, string? back)
    {
        if (!await db.Courses.AnyAsync(c => c.Id == id && c.Status == CourseStatus.Published)) return NotFound();
        var record = await db.StudyRecords.FindAsync(UserId, id)
            ?? db.StudyRecords.Add(new StudyRecord { UserId = UserId, CourseId = id }).Entity;
        record.Saved = save;
        await db.SaveChangesAsync();
        if (Request.Headers["X-Requested-With"] == "fetch") return Ok(new { saved = save });
        return Url.IsLocalUrl(back) ? LocalRedirect(back!) : RedirectToAction(nameof(Index));
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> Viewed(int id)
    {
        if (!await db.Courses.AnyAsync(c => c.Id == id && c.Status == CourseStatus.Published)) return NotFound();
        var record = await db.StudyRecords.FindAsync(UserId, id)
            ?? db.StudyRecords.Add(new StudyRecord { UserId = UserId, CourseId = id }).Entity;
        record.ViewedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> Enroll(int id)
    {
        var course = await db.Courses.SingleOrDefaultAsync(c => c.Id == id && c.Status == CourseStatus.Published);
        if (course == null) return NotFound();
        if (course.TeacherId == UserId) return Forbid();
        var enrollment = await db.Enrollments.FindAsync(UserId, id);
        if (enrollment == null)
            db.Enrollments.Add(new Enrollment { CourseId = id, UserId = UserId });
        else if (enrollment.Status == EnrollmentStatus.Cancelled)
            enrollment.Status = EnrollmentStatus.Active;
        await db.SaveChangesAsync();
        return RedirectToAction("Play", "Learning", new { id });
    }
}
