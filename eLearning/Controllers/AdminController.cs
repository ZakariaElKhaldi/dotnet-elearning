using eLearning.Data;
using eLearning.Models;
using eLearning.Services;
using eLearning.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eLearning.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(ApplicationDbContext db, UserManager<User> users, Curriculum curriculum) : PlatformController
{
    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? filter, CourseStatus? status,
        int memberPage = 1, int coursePage = 1)
    {
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
            query = query.Where(u => u.NormalizedEmail!.Contains(term));
        }
        const int pageSize = 20;
        var memberCount = await query.CountAsync();
        memberPage = Math.Clamp(memberPage, 1, Math.Max(1, (memberCount + pageSize - 1) / pageSize));
        var members = await query.OrderByDescending(u => u.Id).Skip((memberPage - 1) * pageSize).Take(pageSize)
            .Select(u => new Member(u.Id, u.FirstName + " " + u.LastName, u.Email!,
                (from link in db.UserRoles join role in db.Roles on link.RoleId equals role.Id
                 where link.UserId == u.Id select role.Name!).ToList(),
                u.LockoutEnabled && u.LockoutEnd > DateTimeOffset.UtcNow)).ToListAsync();
        var courses = curriculum.Courses.Where(c => c.Status != CourseStatus.Draft);
        if (!string.IsNullOrWhiteSpace(filter))
            courses = courses.Where(c => c.Title.ToLower().Contains(filter.Trim().ToLower()));
        if (status != null) courses = courses.Where(c => c.Status == status);
        var courseCount = await courses.CountAsync();
        coursePage = Math.Clamp(coursePage, 1, Math.Max(1, (courseCount + pageSize - 1) / pageSize));
        var results = await courses.OrderByDescending(c => c.Status == CourseStatus.PendingApproval)
            .ThenByDescending(c => c.Id).Skip((coursePage - 1) * pageSize).Take(pageSize).ToListAsync();
        return View(new AdminDashboard(await db.Users.CountAsync(),
            await db.Enrollments.CountAsync(e => e.Status != EnrollmentStatus.Cancelled), results,
            await db.Categories.OrderBy(c => c.Name).ToListAsync(), members, search, memberPage, memberCount,
            coursePage, courseCount, filter, status, await db.Courses.CountAsync(c => c.Status == CourseStatus.Published),
            await db.Enrollments.CountAsync(e => e.Status == EnrollmentStatus.Completed)));
    }

    [HttpPost]
    public async Task<IActionResult> Teacher(int id, bool enable)
    {
        var member = await users.FindByIdAsync(id.ToString());
        if (member == null || member.Email == null || await users.IsInRoleAsync(member, "Admin")) return NotFound();
        if (await users.IsInRoleAsync(member, "Teacher") == enable) return RedirectToAction(nameof(Index));
        await using var transaction = await db.Database.BeginTransactionAsync();
        var result = enable ? await users.AddToRoleAsync(member, "Teacher")
            : await users.RemoveFromRoleAsync(member, "Teacher");
        if (!result.Succeeded || !(await users.UpdateSecurityStampAsync(member)).Succeeded)
            return Notice("Unable to update access. Refresh and try again.", nameof(Index));
        await transaction.CommitAsync();
        return Notice("Access updated. This member must sign in again.", nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Suspend(int id, bool suspend)
    {
        var member = await users.FindByIdAsync(id.ToString());
        if (member == null || member.Email == null || await users.IsInRoleAsync(member, "Admin"))
            return NotFound();
        await using var transaction = await db.Database.BeginTransactionAsync();
        member.IsActive = !suspend;
        member.LockoutEnabled = true;
        member.LockoutEnd = suspend ? DateTimeOffset.MaxValue : null;
        member.AccessFailedCount = 0;
        var result = await users.UpdateSecurityStampAsync(member);
        if (!result.Succeeded) return Notice("Unable to update this account.", nameof(Index));
        await transaction.CommitAsync();
        return Notice(suspend ? "Account suspended." : "Account restored.", nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Category(string name, int id = 0)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 80)
            return Notice("Choose a category name up to 80 characters.", nameof(Index));
        name = name.Trim();
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(921, 0)");
        if (await db.Categories.AnyAsync(c => c.Id != id && c.Name.ToLower() == name.ToLower()))
            return Notice("That category already exists.", nameof(Index));
        var category = id == 0 ? db.Categories.Add(new Category { Name = name }).Entity
            : await db.Categories.FindAsync(id);
        if (category == null) return NotFound();
        category.Name = name;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> Moderate(int id, string decision, string? feedback)
    {
        var course = await db.Courses.FindAsync(id);
        if (course == null) return NotFound();
        var next = (course.Status, decision) switch
        {
            (CourseStatus.PendingApproval, "approve") => CourseStatus.Published,
            (CourseStatus.PendingApproval, "return") => CourseStatus.Rejected,
            (CourseStatus.Published, "archive") => CourseStatus.Archived,
            (CourseStatus.Archived, "restore") => CourseStatus.Published,
            _ => (CourseStatus?)null
        };
        if (next == null) return BadRequest();
        if (next == CourseStatus.Published && (!(await curriculum.LoadAsync(course)).Ready
            || course.CategoryId == null || course.TeacherId == null)) return BadRequest();
        if (decision == "approve" && course.ReplacesId is int previous)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(920, {previous})");
            var original = await db.Courses.SingleOrDefaultAsync(c => c.Id == previous &&
                c.TeacherId == course.TeacherId && c.Status == CourseStatus.Published);
            if (original == null) return Notice("The original course is no longer published.", nameof(Index));
            original.Status = CourseStatus.Archived;
        }
        if (decision == "return" && (string.IsNullOrWhiteSpace(feedback) || feedback.Length > 1000))
            return Notice("Include a reason for returning the course.", nameof(Index));
        course.Feedback = decision == "return" ? feedback!.Trim() : null;
        course.Status = next.Value;
        if (course.TeacherId is int owner)
        {
            var result = decision == "return" ? "Edits requested" : next.Value.ToString();
            db.Notifications.Add(new Notification
            {
                UserId = owner, Message = $"{result} · {course.Title}",
                Path = Url.Action("Build", "Studio", new { id })!
            });
        }
        await db.SaveChangesAsync();
        return Notice("Course status updated.", nameof(Index));
    }
}
