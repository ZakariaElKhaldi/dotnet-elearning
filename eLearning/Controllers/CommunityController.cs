using eLearning.Data;
using eLearning.Models;
using eLearning.Services;
using eLearning.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eLearning.Controllers;

public class CommunityController(ApplicationDbContext db) : PlatformController
{
    private IQueryable<Notification> Inbox => db.Notifications.Where(n => n.UserId == UserId);

    [HttpGet]
    public async Task<IActionResult> Index(int? before)
    {
        var query = Inbox.AsNoTracking();
        if (before.HasValue) query = query.Where(n => n.Id < before);
        return View(await query.OrderByDescending(n => n.Id).Take(21).ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Read(int through)
    {
        await Inbox.Where(n => !n.Read && n.Id <= through)
            .ExecuteUpdateAsync(n => n.SetProperty(x => x.Read, true));
        return RedirectToAction(nameof(Index));
    }

    private async Task<Course?> AccessibleAsync(int id)
    {
        var admin = User.IsInRole("Admin");
        var teacher = User.IsInRole("Teacher");
        return await db.Courses.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id &&
            (c.Status == CourseStatus.Published || c.Status == CourseStatus.Archived) &&
            (admin || (teacher && c.TeacherId == UserId) || db.Enrollments.Any(e => e.UserId == UserId
                && e.CourseId == id && e.Status != EnrollmentStatus.Cancelled)));
    }

    private bool CanManage(Course course) => User.IsInRole("Admin") ||
        (course.TeacherId == UserId && User.IsInRole("Teacher"));

    [HttpGet]
    public async Task<IActionResult> Discuss(int id, int? before, int? post)
    {
        var course = await AccessibleAsync(id);
        if (course == null) return NotFound();
        var query = db.CoursePosts.AsNoTracking().Where(p => p.CourseId == id);
        if (post.HasValue) query = query.Where(p => p.Id == post);
        else if (before.HasValue) query = query.Where(p => p.Id < before);
        var posts = await query.Include(p => p.User).OrderByDescending(p => p.Id).Take(21).ToListAsync();
        return View(new Discussion(course, CanManage(course), posts, post.HasValue));
    }

    [HttpPost, CourseWrite, Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("posting")]
    public async Task<IActionResult> Post(int id, string body, int? replyTo)
    {
        var course = await AccessibleAsync(id);
        if (course == null) return NotFound();
        if (string.IsNullOrWhiteSpace(body) || body.Length > 1500)
            return Notice("Enter up to 1,500 characters.", nameof(Discuss), new { id });
        var staff = CanManage(course);
        CoursePost post;
        List<int> recipients;
        string action;
        if (replyTo.HasValue)
        {
            if (!staff) return Forbid();
            var question = await db.CoursePosts.SingleOrDefaultAsync(p => p.CourseId == id &&
                p.Id == replyTo && !p.Announcement && p.Reply == null);
            if (question == null) return NotFound();
            post = question;
            post.Reply = body.Trim();
            recipients = [post.UserId];
            action = "Your question was answered";
        }
        else
        {
            post = new CoursePost { CourseId = id, UserId = UserId, Body = body.Trim(), Announcement = staff };
            db.CoursePosts.Add(post);
            if (staff)
                recipients = await db.Enrollments.Where(e => e.CourseId == id && e.Status != EnrollmentStatus.Cancelled)
                    .Select(e => e.UserId).ToListAsync();
            else if (course.TeacherId is int teacher && await db.Users.AnyAsync(u => u.Id == teacher && u.Email != null))
                recipients = [teacher];
            else
                recipients = await (from link in db.UserRoles join role in db.Roles on link.RoleId equals role.Id
                    where role.Name == "Admin" select link.UserId).ToListAsync();
            action = staff ? "Announcement" : "New question";
        }
        await db.SaveChangesAsync();
        var path = Url.Action(nameof(Discuss), new { id, post = post.Id })!;
        db.Notifications.AddRange(recipients.Where(uid => uid != UserId).Select(uid =>
            new Notification { UserId = uid, Path = path, Message = $"{action} · {course.Title}" }));
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Discuss), new { id, post = post.Id });
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> Remove(int id, int post)
    {
        var course = await AccessibleAsync(id);
        if (course == null) return NotFound();
        var item = await db.CoursePosts.SingleOrDefaultAsync(p => p.CourseId == id && p.Id == post);
        if (item == null || (item.UserId != UserId && !CanManage(course))) return NotFound();
        var path = Url.Action(nameof(Discuss), new { id, post })!;
        await db.Notifications.Where(n => n.Path == path).ExecuteDeleteAsync();
        db.CoursePosts.Remove(item);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Discuss), new { id });
    }
}
