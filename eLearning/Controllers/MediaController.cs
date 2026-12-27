using eLearning.Data;
using eLearning.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eLearning.Controllers;

public class MediaController(ApplicationDbContext db) : PlatformController
{
    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Read(Guid id)
    {
        var path = "/Media/Read/" + id;
        var userId = User.Identity!.IsAuthenticated ? UserId : -1;
        var admin = User.IsInRole("Admin");
        var permitted = await db.Courses.AnyAsync(c => c.ThumbnailUrl == path &&
            (admin || c.TeacherId == userId || c.Status == CourseStatus.Published ||
                db.Enrollments.Any(e => e.CourseId == c.Id && e.UserId == userId && e.Status != EnrollmentStatus.Cancelled)));
        if (!permitted && userId > 0)
        {
            permitted = await db.Lessons.AnyAsync(l => (l.VideoUrl == path || l.AttachmentUrl == path)
                && (admin || l.Chapter.Course.TeacherId == userId ||
                    db.Enrollments.Any(e => e.CourseId == l.Chapter.CourseId && e.UserId == userId
                        && e.Status != EnrollmentStatus.Cancelled)));
        }
        if (!permitted) return NotFound();
        var file = await db.Uploads.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id);
        if (file == null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Content-Security-Policy"] = "default-src 'none'; sandbox";
        return file.ContentType == "application/pdf"
            ? File(file.Bytes, file.ContentType, "lesson.pdf")
            : File(file.Bytes, file.ContentType, enableRangeProcessing: true);
    }
}
