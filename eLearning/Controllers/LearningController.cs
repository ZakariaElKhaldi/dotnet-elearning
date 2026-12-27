using eLearning.Data;
using eLearning.Models;
using eLearning.Services;
using eLearning.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eLearning.Controllers;

public class LearningController(ApplicationDbContext db, Curriculum curriculum, Assessment assessment)
    : PlatformController
{
    private IQueryable<Enrollment> MyCourses => db.Enrollments.Where(e =>
        e.UserId == UserId && e.Status != EnrollmentStatus.Cancelled &&
        (e.Course.Status == CourseStatus.Published || e.Course.Status == CourseStatus.Archived));

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var courses = await MyCourses.Include(e => e.Course).ThenInclude(c => c.Category)
            .OrderByDescending(e => e.EnrolledAt)
            .Select(e => new StudentCourse(e.Course,
                db.LessonProgress.Count(p => p.UserId == UserId && p.IsCompleted && p.Lesson.Chapter.CourseId == e.CourseId)
                + db.QuizAttempts.Where(a => a.UserId == UserId && a.IsPassed && a.Quiz.Chapter.CourseId == e.CourseId)
                    .Select(a => a.QuizId).Distinct().Count(),
                db.Lessons.Count(l => l.Chapter.CourseId == e.CourseId) + db.Quizzes.Count(q => q.Chapter.CourseId == e.CourseId),
                db.Certificates.Where(c => c.UserId == UserId && c.CourseId == e.CourseId)
                    .Select(c => (Guid?)c.CertificateCode).FirstOrDefault())).ToListAsync();
        return View(courses);
    }

    [HttpGet]
    public async Task<IActionResult> Play(int id, int? lessonId, int? quizId)
    {
        var enrollment = await MyCourses.Include(e => e.Course).SingleOrDefaultAsync(e => e.CourseId == id);
        if (enrollment == null) return NotFound();
        var outline = await curriculum.LoadAsync(enrollment.Course);
        var progress = await curriculum.ProgressAsync(id, UserId);
        var steps = outline.Steps;
        var current = lessonId != null || quizId != null
            ? steps.SingleOrDefault(s => s.LessonId == lessonId && s.QuizId == quizId)
            : steps.FirstOrDefault(s => !progress.Done(s)) ?? steps.LastOrDefault();
        if (current == null) return NotFound();

        var lesson = outline.Sections.SelectMany(s => s.Lessons).SingleOrDefault(l => l.Id == current.LessonId);
        var quiz = outline.Sections.SelectMany(s => s.Quizzes).SingleOrDefault(q => q.Id == current.QuizId);
        var seconds = lesson == null ? 0 : (await db.LessonProgress.FindAsync(UserId, lesson.Id))?.LastWatchedSecond ?? 0;
        var certificate = await db.Certificates.SingleOrDefaultAsync(c => c.CourseId == id && c.UserId == UserId);
        var review = await db.Reviews.SingleOrDefaultAsync(r => r.CourseId == id && r.UserId == UserId);
        return View(new Player(outline, progress, current, lesson, quiz,
            quiz == null ? [] : await assessment.QuestionsAsync(quiz.Id),
            quiz == null ? [] : await db.QuizAttempts.Where(a => a.QuizId == quiz.Id && a.UserId == UserId)
                .OrderByDescending(a => a.Id).ToListAsync(), certificate, review, seconds));
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> Complete(int id, int lessonId)
    {
        var enrollment = await MyCourses.SingleOrDefaultAsync(e => e.CourseId == id);
        if (enrollment == null || !await db.Lessons.AnyAsync(l => l.Id == lessonId && l.Chapter.CourseId == id))
            return NotFound();
        var progress = await GetProgress(lessonId);
        progress.IsCompleted = true;
        progress.CompletedAt ??= DateTime.UtcNow;
        await db.SaveChangesAsync();
        return await ContinueAsync(enrollment);
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> Bookmark(int id, int lessonId, int seconds)
    {
        if (!ModelState.IsValid || seconds < 0 || !await MyCourses.AnyAsync(e => e.CourseId == id)
            || !await db.Lessons.AnyAsync(l => l.Id == lessonId && l.Chapter.CourseId == id && l.VideoUrl != null))
            return BadRequest();
        (await GetProgress(lessonId)).LastWatchedSecond = seconds;
        await db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<LessonProgress> GetProgress(int lessonId)
    {
        var row = await db.LessonProgress.FindAsync(UserId, lessonId);
        return row ?? db.LessonProgress.Add(new LessonProgress { UserId = UserId, LessonId = lessonId }).Entity;
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> Submit(int id, int quizId, Dictionary<int, int> choices)
    {
        var enrollment = await MyCourses.SingleOrDefaultAsync(e => e.CourseId == id);
        if (enrollment == null) return NotFound();
        var quiz = await db.Quizzes.SingleOrDefaultAsync(q => q.Id == quizId && q.Chapter.CourseId == id);
        if (quiz == null) return NotFound();
        if (await db.QuizAttempts.AnyAsync(a => a.QuizId == quizId && a.UserId == UserId && a.IsPassed))
            return RedirectToAction(nameof(Play), new { id, quizId });
        var attempt = ModelState.IsValid ? await assessment.GradeAsync(quiz, UserId, choices) : null;
        if (attempt == null) return BadRequest();
        if (!attempt.IsPassed)
            return Notice($"You scored {attempt.Score:0.##}%. Review the chapter and try again.", nameof(Play), new { id, quizId });
        TempData["Message"] = $"Quiz passed with {attempt.Score:0.##}%.";
        return await ContinueAsync(enrollment);
    }

    private async Task<IActionResult> ContinueAsync(Enrollment enrollment)
    {
        var id = enrollment.CourseId;
        var certificate = await curriculum.TryCompleteAsync(enrollment);
        return certificate == null
            ? RedirectToAction(nameof(Play), new { id })
            : RedirectToAction(nameof(Certificate), new { code = certificate.CertificateCode });
    }

    [HttpGet]
    public async Task<IActionResult> Certificate(Guid code)
    {
        var certificate = await db.Certificates.Include(c => c.Course).Include(c => c.User)
            .SingleOrDefaultAsync(c => c.UserId == UserId && c.CertificateCode == code);
        return certificate == null ? NotFound() : View(certificate);
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> Review(int id, ReviewViewModel input)
    {
        if (!await MyCourses.AnyAsync(e => e.CourseId == id && e.Status == EnrollmentStatus.Completed))
            return Forbid();
        if (!ModelState.IsValid) return Notice("Choose 1–5 stars and keep comments under 1,000 characters.", nameof(Play), new { id });
        var review = await db.Reviews.SingleOrDefaultAsync(r => r.CourseId == id && r.UserId == UserId)
            ?? db.Reviews.Add(new Review { UserId = UserId, CourseId = id }).Entity;
        review.Rating = input.Rating;
        review.Comment = input.Comment?.Trim();
        await db.SaveChangesAsync();
        return Notice("Review saved.", nameof(Play), new { id });
    }
}
