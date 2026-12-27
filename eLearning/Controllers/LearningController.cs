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
    public async Task<IActionResult> Index([FromServices] StudentHome home, string? tab) =>
        View(await home.LoadAsync(UserId, MyCourses, tab));

    [HttpGet]
    public IActionResult Reminder(TimeOnly? time)
    {
        if (time == null) return BadRequest();
        var stamp = DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ", System.Globalization.CultureInfo.InvariantCulture);
        var start = DateTime.UtcNow.Date.AddDays(1).Add(time.Value.ToTimeSpan())
            .ToString("yyyyMMddTHHmmss", System.Globalization.CultureInfo.InvariantCulture);
        // A floating local time follows the learner's calendar timezone.
        var calendar = string.Join("\r\n", "BEGIN:VCALENDAR", "VERSION:2.0", "PRODID:-//eLearning//Study//EN",
            "BEGIN:VEVENT", $"UID:{Guid.NewGuid()}@elearning", $"DTSTAMP:{stamp}", $"DTSTART:{start}",
            "DURATION:PT15M", "RRULE:FREQ=DAILY", "SUMMARY:Study with eLearning", "BEGIN:VALARM",
            "TRIGGER:PT0M", "ACTION:DISPLAY", "DESCRIPTION:Study with eLearning", "END:VALARM",
            "END:VEVENT", "END:VCALENDAR", "");
        return File(System.Text.Encoding.UTF8.GetBytes(calendar), "text/calendar", "study.ics");
    }

    [HttpPost]
    public async Task<IActionResult> Goal(int days)
    {
        if (days is < 1 or > 7) return BadRequest();
        await db.Users.Where(u => u.Id == UserId).ExecuteUpdateAsync(u => u.SetProperty(x => x.WeeklyGoal, days));
        return Notice("Goal updated.", nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Play(int id, int? lessonId, int? quizId)
    {
        var enrollment = await MyCourses.Include(e => e.Course).SingleOrDefaultAsync(e => e.CourseId == id);
        if (enrollment == null) return NotFound();
        var outline = await curriculum.LoadAsync(enrollment.Course);
        var progress = await curriculum.ProgressAsync(id, UserId);
        var steps = outline.Steps;
        var record = await db.StudyRecords.FindAsync(UserId, id);
        var last = steps.FirstOrDefault(s => s.LessonId == record?.LessonId && s.QuizId == record?.QuizId);
        var current = lessonId != null || quizId != null
            ? steps.SingleOrDefault(s => s.LessonId == lessonId && s.QuizId == quizId)
            : last != null && !progress.Done(last) ? last
            : steps.FirstOrDefault(s => !progress.Done(s)) ?? last ?? steps.LastOrDefault();
        if (current == null) return NotFound();

        var lesson = outline.Sections.SelectMany(s => s.Lessons).SingleOrDefault(l => l.Id == current.LessonId);
        var quiz = outline.Sections.SelectMany(s => s.Quizzes).SingleOrDefault(q => q.Id == current.QuizId);
        var row = lesson == null ? null : await db.LessonProgress.FindAsync(UserId, lesson.Id);
        var certificate = await db.Certificates.SingleOrDefaultAsync(c => c.CourseId == id && c.UserId == UserId);
        var review = await db.Reviews.SingleOrDefaultAsync(r => r.CourseId == id && r.UserId == UserId);
        var attempts = quiz == null ? new List<QuizAttempt>() : await db.QuizAttempts
            .Where(a => a.QuizId == quiz.Id && a.UserId == UserId).OrderByDescending(a => a.Id).ToListAsync();
        var hints = new List<string>();
        if (attempts.FirstOrDefault() is { IsPassed: false } failed)
            hints = await db.StudentAnswers.Where(a => a.QuizAttemptId == failed.Id && !a.Answer.IsCorrect)
                .Select(a => a.Question.Explanation ?? ("Review: " + a.Question.Text)).ToListAsync();

        return View(new Player(outline, progress, current, lesson, quiz,
            quiz == null ? [] : await assessment.QuestionsAsync(quiz.Id),
            attempts, certificate, review, row?.LastWatchedSecond ?? 0, row?.Note, hints));
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> Visit(int id, int? lessonId, int? quizId)
    {
        if (!await MyCourses.AnyAsync(e => e.CourseId == id)) return NotFound();
        if (lessonId.HasValue == quizId.HasValue) return BadRequest();
        if (lessonId != null && !await db.Lessons.AnyAsync(l => l.Id == lessonId && l.Chapter.CourseId == id)) return NotFound();
        if (quizId != null && !await db.Quizzes.AnyAsync(q => q.Id == quizId && q.Chapter.CourseId == id)) return NotFound();

        var record = await db.StudyRecords.FindAsync(UserId, id)
            ?? db.StudyRecords.Add(new StudyRecord { UserId = UserId, CourseId = id }).Entity;
        record.LessonId = lessonId;
        record.QuizId = quizId;
        record.StudiedAt = record.ViewedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> Note(int id, int lessonId, string? note)
    {
        if (note?.Length > 10000) return BadRequest();
        if (!await MyCourses.AnyAsync(e => e.CourseId == id)
            || !await db.Lessons.AnyAsync(l => l.Id == lessonId && l.Chapter.CourseId == id)) return NotFound();
        (await GetProgress(lessonId)).Note = note?.Trim();
        await db.SaveChangesAsync();
        return Notice("Notes saved.", nameof(Play), new { id, lessonId });
    }

    [HttpGet]
    public async Task<IActionResult> Download(Guid code)
    {
        var certificate = await db.Certificates.Include(c => c.Course).Include(c => c.User)
            .SingleOrDefaultAsync(c => c.UserId == UserId && c.CertificateCode == code);
        return certificate == null ? NotFound() :
            File(CertificatePdf.Create(certificate), "application/pdf", "eLearning-certificate.pdf");
    }

    [HttpGet, Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public async Task<IActionResult> Verify(Guid code)
    {
        var certificate = await db.Certificates.AsNoTracking().Include(c => c.Course).Include(c => c.User)
            .SingleOrDefaultAsync(c => c.CertificateCode == code);
        if (certificate == null) return NotFound();
        Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
        return View(certificate);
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
