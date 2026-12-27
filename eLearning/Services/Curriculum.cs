using eLearning.Data;
using eLearning.Models;
using eLearning.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace eLearning.Services;

public class Curriculum(ApplicationDbContext db)
{
    public IQueryable<Course> Courses => db.Courses.Include(c => c.Teacher).Include(c => c.Category);

    public async Task<Outline> LoadAsync(Course course)
    {
        var chapters = await db.Chapters.Where(c => c.CourseId == course.Id)
            .OrderBy(c => c.OrderIndex).ThenBy(c => c.Id).ToListAsync();
        var lessons = await db.Lessons.Where(l => l.Chapter.CourseId == course.Id)
            .OrderBy(l => l.OrderIndex).ThenBy(l => l.Id).ToListAsync();
        var quizzes = await db.Quizzes.Where(q => q.Chapter.CourseId == course.Id)
            .OrderBy(q => q.Id).ToListAsync();
        return new(course, chapters.Select(c => new Section(c,
            lessons.Where(l => l.ChapterId == c.Id).ToList(),
            quizzes.Where(q => q.ChapterId == c.Id).ToList())).ToList());
    }

    public async Task<Progress> ProgressAsync(int courseId, int userId)
    {
        var lessons = await db.LessonProgress.Where(p => p.UserId == userId && p.IsCompleted
            && p.Lesson.Chapter.CourseId == courseId).Select(p => p.LessonId).ToHashSetAsync();
        var quizzes = await db.QuizAttempts.Where(a => a.UserId == userId && a.IsPassed
            && a.Quiz.Chapter.CourseId == courseId).Select(a => a.QuizId).ToHashSetAsync();
        return new(lessons, quizzes);
    }

    // Called inside the same course transaction as the lesson completion or passing attempt.
    public async Task<Certificate?> TryCompleteAsync(Enrollment enrollment)
    {
        if (enrollment.Status != EnrollmentStatus.Active) return null;
        var id = enrollment.CourseId;
        var progress = await ProgressAsync(id, enrollment.UserId);
        var lessonCount = await db.Lessons.CountAsync(l => l.Chapter.CourseId == id);
        var quizCount = await db.Quizzes.CountAsync(q => q.Chapter.CourseId == id);
        if (lessonCount == 0 || progress.Lessons.Count != lessonCount || progress.Quizzes.Count != quizCount)
            return null;

        enrollment.Status = EnrollmentStatus.Completed;
        enrollment.CompletedAt = DateTime.UtcNow;
        var certificate = new Certificate { CourseId = id, UserId = enrollment.UserId };
        db.Certificates.Add(certificate);
        await db.SaveChangesAsync();
        return certificate;
    }
}
