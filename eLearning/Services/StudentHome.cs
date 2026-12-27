using eLearning.Data;
using eLearning.Models;
using eLearning.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace eLearning.Services;

public class StudentHome(ApplicationDbContext db)
{
    public async Task<Dashboard> LoadAsync(int userId, IQueryable<Enrollment> enrollments, string? tab)
    {
        var user = await db.Users.Where(u => u.Id == userId).Select(u => new { u.FirstName, u.WeeklyGoal }).SingleAsync();
        var records = db.StudyRecords.Where(r => r.UserId == userId);
        var progress = db.LessonProgress.Where(p => p.UserId == userId && p.IsCompleted);
        var passed = db.QuizAttempts.Where(a => a.UserId == userId && a.IsPassed);
        var courses = await enrollments.AsNoTracking().Include(e => e.Course).ThenInclude(c => c.Category)
            .OrderByDescending(e => records.Where(r => r.CourseId == e.CourseId)
                .Select(r => r.StudiedAt).FirstOrDefault() ?? e.EnrolledAt)
            .Select(e => new StudentCourse(e.Course,
                progress.Count(p => p.Lesson.Chapter.CourseId == e.CourseId)
                + passed.Where(a => a.Quiz.Chapter.CourseId == e.CourseId).Select(a => a.QuizId).Distinct().Count(),
                db.Lessons.Count(l => l.Chapter.CourseId == e.CourseId) + db.Quizzes.Count(q => q.Chapter.CourseId == e.CourseId),
                db.Certificates.Where(c => c.UserId == userId && c.CourseId == e.CourseId)
                    .Select(c => (Guid?)c.CertificateCode).FirstOrDefault(),
                db.Lessons.Where(l => l.Chapter.CourseId == e.CourseId && !progress.Any(p => p.LessonId == l.Id))
                    .Sum(l => l.DurationMinutes))).ToListAsync();

        var activity = await progress.Where(p => p.CompletedAt != null).Select(p => p.CompletedAt!.Value.Date)
            .Union(passed.Where(a => a.FinishedAt != null).Select(a => a.FinishedAt!.Value.Date)).ToHashSetAsync();
        var today = DateTime.UtcNow.Date;
        var streak = 0;
        var end = activity.Contains(today) ? today : today.AddDays(-1);
        while (activity.Contains(end.AddDays(-streak))) streak++;

        var saved = records.Where(r => r.Course.Status == CourseStatus.Published && r.Saved);
        var library = db.Courses.AsNoTracking().Include(c => c.Category)
            .Where(c => c.Status == CourseStatus.Published && c.TeacherId != userId);
        if (tab is not ("saved" or "recent" or "finished")) tab = "active";
        var suggestions = tab switch
        {
            "saved" => db.Courses.Include(c => c.Category).Where(c => saved.Any(s => s.CourseId == c.Id)).OrderByDescending(c => c.Id).AsQueryable(),
            "recent" => db.Courses.Include(c => c.Category).Where(c => c.Status == CourseStatus.Published && records.Any(r => r.CourseId == c.Id && r.ViewedAt != null))
                .OrderByDescending(c => records.Where(r => r.CourseId == c.Id).Select(r => r.ViewedAt).First()).Take(9),
            "active" => library.Where(c => !enrollments.Any(e => e.CourseId == c.Id))
                .OrderByDescending(c => enrollments.Any(e => e.Course.CategoryId == c.CategoryId))
                .ThenByDescending(c => c.Id).Take(3),
            _ => library.Where(c => false)
        };
        return new Dashboard(user.FirstName, courses, user.WeeklyGoal, today, activity, streak, tab,
            await suggestions.ToListAsync(),
            await saved.Select(r => r.CourseId).ToHashSetAsync());
    }
}
