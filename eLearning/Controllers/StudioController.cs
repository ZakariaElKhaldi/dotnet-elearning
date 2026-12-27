using eLearning.Data;
using eLearning.Models;
using eLearning.Services;
using eLearning.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eLearning.Controllers;

[Authorize(Roles = "Teacher,Admin")]
public class StudioController(ApplicationDbContext db, Curriculum curriculum, Assessment assessment,
    CourseMedia media, CourseCopies copies) : PlatformController
{
    private IQueryable<Course> Owned => db.Courses.Where(c => c.TeacherId == UserId);
    private IQueryable<Course> Editable => Owned.Where(c =>
        c.Status == CourseStatus.Draft || c.Status == CourseStatus.Rejected);

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var courses = await Owned.OrderByDescending(c => c.Id).Select(c => new TeacherCourse(c,
            db.Enrollments.Count(e => e.CourseId == c.Id && e.Status != EnrollmentStatus.Cancelled),
            db.Enrollments.Count(e => e.CourseId == c.Id && e.Status == EnrollmentStatus.Completed))).ToListAsync();
        return View(courses);
    }

    [HttpGet]
    public async Task<IActionResult> Build(int id)
    {
        var course = await curriculum.Courses.SingleOrDefaultAsync(c => c.Id == id);
        if (course == null || (course.TeacherId != UserId && !User.IsInRole("Admin"))) return NotFound();
        var students = await db.Enrollments.Where(e => e.CourseId == id && e.Status != EnrollmentStatus.Cancelled)
            .OrderBy(e => e.User.LastName).Select(e => new RosterEntry(e.User.FirstName + " " + e.User.LastName,
                db.LessonProgress.Count(p => p.UserId == e.UserId && p.IsCompleted && p.Lesson.Chapter.CourseId == id),
                db.QuizAttempts.Where(a => a.UserId == e.UserId && a.IsPassed && a.Quiz.Chapter.CourseId == id)
                    .Select(a => a.QuizId).Distinct().Count(), e.CompletedAt)).ToListAsync();
        var questions = await db.Questions.AsNoTracking().Where(q => q.Quiz.Chapter.CourseId == id)
            .OrderBy(q => q.OrderIndex).Select(q => new
            {
                q.QuizId, q.Text,
                Options = db.Answers.Where(a => a.QuestionId == q.Id).OrderBy(a => a.Id).ToList()
            }).ToListAsync();
        var previews = questions.GroupBy(q => q.QuizId).ToDictionary(group => group.Key,
            group => group.Select(q => new QuestionPreview(q.Text, q.Options)).ToList());
        return View(new StudioCourse(await curriculum.LoadAsync(course), students,
            await Editable.AnyAsync(c => c.Id == id), previews,
            await db.QuizAttempts.Where(a => a.Quiz.Chapter.CourseId == id).AverageAsync(a => a.Score)));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id = 0)
    {
        var input = new CourseFormViewModel();
        if (id != 0)
        {
            var course = await Editable.SingleOrDefaultAsync(c => c.Id == id);
            if (course == null) return NotFound();
            input.Title = course.Title;
            input.Description = course.Description;
            input.Level = course.Level;
            input.CategoryId = course.CategoryId;
        }
        input.Categories = await db.Categories.OrderBy(c => c.Name).ToListAsync();
        return View(input);
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> Edit(CourseFormViewModel input, int id = 0)
    {
        var course = id == 0 ? new Course { Title = "", Description = "", TeacherId = UserId }
            : await Editable.SingleOrDefaultAsync(c => c.Id == id);
        if (course == null) return NotFound();
        input.Categories = await db.Categories.OrderBy(c => c.Name).ToListAsync();
        if (input.Categories.All(c => c.Id != input.CategoryId))
            ModelState.AddModelError(nameof(input.CategoryId), "Choose an existing category.");
        if (!ModelState.IsValid) return View(input);
        var cover = await media.StoreAsync(input.Cover, MediaKind.Cover, ModelState);
        if (!ModelState.IsValid) return View(input);
        course.ThumbnailUrl = cover ?? course.ThumbnailUrl;
        course.Title = input.Title.Trim();
        course.Description = input.Description.Trim();
        course.Level = input.Level;
        course.CategoryId = input.CategoryId;
        course.UpdatedAt = DateTime.UtcNow;
        if (id == 0) db.Courses.Add(course);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Build), new { id = course.Id });
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> RequestReview(int id)
    {
        var course = await Editable.SingleOrDefaultAsync(c => c.Id == id);
        if (course == null) return NotFound();
        if (!(await curriculum.LoadAsync(course)).Ready)
            return Notice("Add at least one chapter and a lesson in every chapter.", nameof(Build), new { id });
        course.Status = CourseStatus.PendingApproval;
        await db.SaveChangesAsync();
        return Notice("Submitted for review.", nameof(Build), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Chapter(int id, int item = 0)
    {
        if (!await Editable.AnyAsync(c => c.Id == id)) return NotFound();
        var chapters = db.Chapters.Where(c => c.CourseId == id);
        if (item == 0) return View(new ChapterFormViewModel { OrderIndex = await chapters.CountAsync() + 1 });
        var chapter = await chapters.SingleOrDefaultAsync(c => c.Id == item);
        return chapter == null ? NotFound() : View(new ChapterFormViewModel
            { Title = chapter.Title, OrderIndex = chapter.OrderIndex });
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> Chapter(int id, ChapterFormViewModel input, int item = 0)
    {
        if (!await Editable.AnyAsync(c => c.Id == id)) return NotFound();
        if (!ModelState.IsValid) return View(input);
        var chapter = item == 0 ? new Chapter { CourseId = id, Title = "" }
            : await db.Chapters.SingleOrDefaultAsync(c => c.Id == item && c.CourseId == id);
        if (chapter == null) return NotFound();
        chapter.Title = input.Title.Trim();
        var siblings = await db.Chapters.Where(c => c.CourseId == id && c.Id != item)
            .OrderBy(c => c.OrderIndex).ThenBy(c => c.Id).ToListAsync();
        siblings.Insert(Math.Min(input.OrderIndex - 1, siblings.Count), chapter);
        for (int i = 0; i < siblings.Count; i++) siblings[i].OrderIndex = i + 1;
        if (item == 0) db.Chapters.Add(chapter);
        return await SaveAsync(id);
    }

    private async Task<bool> CanEditChapter(int id, int chapterId) =>
        await Editable.AnyAsync(c => c.Id == id && db.Chapters.Any(h => h.CourseId == c.Id && h.Id == chapterId));

    [HttpGet]
    public async Task<IActionResult> Lesson(int id, int chapterId, int item = 0)
    {
        if (!await CanEditChapter(id, chapterId)) return NotFound();
        var lessons = db.Lessons.Where(l => l.ChapterId == chapterId);
        if (item == 0) return View(new LessonFormViewModel { OrderIndex = await lessons.CountAsync() + 1 });
        var lesson = await lessons.SingleOrDefaultAsync(l => l.Id == item);
        return lesson == null ? NotFound() : View(new LessonFormViewModel
        {
            Title = lesson.Title, OrderIndex = lesson.OrderIndex, Content = lesson.Content,
            HasVideo = ExistingUpload(lesson.VideoUrl) != null,
            HasResource = ExistingUpload(lesson.AttachmentUrl) != null,
            VideoUrl = ExistingUpload(lesson.VideoUrl) == null ? lesson.VideoUrl : null,
            AttachmentUrl = ExistingUpload(lesson.AttachmentUrl) == null ? lesson.AttachmentUrl : null,
            DurationMinutes = lesson.DurationMinutes
        });
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> Lesson(int id, int chapterId, LessonFormViewModel input, int item = 0)
    {
        if (!await CanEditChapter(id, chapterId)) return NotFound();
        var lesson = item == 0 ? new Lesson { ChapterId = chapterId, Title = "" }
            : await db.Lessons.SingleOrDefaultAsync(l => l.ChapterId == chapterId && l.Id == item);
        if (lesson == null) return NotFound();
        input.HasVideo = ExistingUpload(lesson.VideoUrl) != null;
        input.HasResource = ExistingUpload(lesson.AttachmentUrl) != null;
        if (!ModelState.IsValid) return View(input);
        var video = await media.StoreAsync(input.Video, MediaKind.Video, ModelState);
        var resource = await media.StoreAsync(input.Resource, MediaKind.Document, ModelState);
        lesson.VideoUrl = video ?? input.VideoUrl ?? (input.RemoveVideo ? null : ExistingUpload(lesson.VideoUrl));
        lesson.AttachmentUrl = resource ?? input.AttachmentUrl ??
            (input.RemoveResource ? null : ExistingUpload(lesson.AttachmentUrl));
        if (string.IsNullOrWhiteSpace(input.Content) && lesson.VideoUrl == null)
            ModelState.AddModelError("", "Add lesson text or a video.");
        if (!ModelState.IsValid) return View(input);
        lesson.Title = input.Title.Trim();
        lesson.Content = input.Content?.Trim();
        lesson.DurationMinutes = input.DurationMinutes;
        var siblings = await db.Lessons.Where(l => l.ChapterId == chapterId && l.Id != item)
            .OrderBy(l => l.OrderIndex).ThenBy(l => l.Id).ToListAsync();
        siblings.Insert(Math.Min(input.OrderIndex - 1, siblings.Count), lesson);
        for (int i = 0; i < siblings.Count; i++) siblings[i].OrderIndex = i + 1;
        if (item == 0) db.Lessons.Add(lesson);
        return await SaveAsync(id);
    }

    [HttpGet]
    public async Task<IActionResult> Quiz(int id, int chapterId, int item = 0)
    {
        if (!await CanEditChapter(id, chapterId)) return NotFound();
        if (item == 0) return View(new QuizFormViewModel { Questions = [new()] });
        var quiz = await db.Quizzes.SingleOrDefaultAsync(q => q.Id == item && q.ChapterId == chapterId);
        if (quiz == null) return NotFound();
        var questions = await db.Questions.Where(q => q.QuizId == item).OrderBy(q => q.OrderIndex).ToListAsync();
        var answers = await db.Answers.Where(a => a.Question.QuizId == item).OrderBy(a => a.Id).ToListAsync();
        var input = new QuizFormViewModel { Title = quiz.Title, PassingScore = quiz.PassingScore };
        foreach (var question in questions)
        {
            var options = answers.Where(a => a.QuestionId == question.Id).ToList();
            input.Questions.Add(new QuestionFormViewModel
            {
                Text = question.Text, Explanation = question.Explanation,
                Answers = options.Select(a => a.Text).ToList(),
                CorrectAnswerIndex = options.FindIndex(a => a.IsCorrect)
            });
        }
        return View(input);
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> Quiz(int id, int chapterId, QuizFormViewModel input, int item = 0)
    {
        if (!await CanEditChapter(id, chapterId)) return NotFound();
        if (!ModelState.IsValid) return View(input);
        if (!await assessment.SetQuizAsync(chapterId, item, input)) return NotFound();
        return await SaveAsync(id);
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> Delete(int id, string kind, int item)
    {
        var course = await Editable.SingleOrDefaultAsync(c => c.Id == id);
        if (course == null) return NotFound();
        if (kind == "course" && item == id)
        {
            db.Courses.Remove(course);
            await db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        var deleted = kind switch
        {
            "chapter" => await db.Chapters.Where(c => c.CourseId == id && c.Id == item).ExecuteDeleteAsync(),
            "lesson" => await db.Lessons.Where(l => l.Chapter.CourseId == id && l.Id == item).ExecuteDeleteAsync(),
            "quiz" => await db.Quizzes.Where(q => q.Chapter.CourseId == id && q.Id == item).ExecuteDeleteAsync(),
            _ => 0
        };
        return deleted == 0 ? NotFound() : RedirectToAction(nameof(Build), new { id });
    }

    private static string? ExistingUpload(string? url) =>
        url?.StartsWith("/Media/Read/", StringComparison.Ordinal) == true ? url : null;

    [HttpGet]
    public async Task<IActionResult> Preview(int id, int? lessonId, int? quizId)
    {
        var course = await Owned.SingleOrDefaultAsync(c => c.Id == id);
        if (course == null) return NotFound();
        var outline = await curriculum.LoadAsync(course);
        var step = lessonId == null && quizId == null ? outline.Steps.FirstOrDefault()
            : outline.Steps.SingleOrDefault(s => s.LessonId == lessonId && s.QuizId == quizId);
        if (step == null) return NotFound();
        var lesson = outline.Sections.SelectMany(s => s.Lessons).SingleOrDefault(l => l.Id == step.LessonId);
        var quiz = outline.Sections.SelectMany(s => s.Quizzes).SingleOrDefault(q => q.Id == step.QuizId);
        return View("~/Views/Learning/Play.cshtml", new Player(outline, new Progress([], []), step,
            lesson, quiz, quiz == null ? [] : await assessment.QuestionsAsync(quiz.Id),
            [], null, null, 0, null, [], true));
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> Copy(int id, bool revision = false)
    {
        var course = await Owned.SingleOrDefaultAsync(c => c.Id == id);
        if (course == null) return NotFound();
        if (revision && course.Status != CourseStatus.Published) return BadRequest();
        if (revision && await db.Courses.AnyAsync(c => c.ReplacesId == id &&
            (c.Status == CourseStatus.Draft || c.Status == CourseStatus.Rejected || c.Status == CourseStatus.PendingApproval)))
            return Notice("A revision is already in progress.", nameof(Index));
        var draft = await copies.DraftAsync(course, revision);
        return RedirectToAction(nameof(Build), new { id = draft.Id });
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> CopyLesson(int id, int item)
    {
        if (!await Editable.AnyAsync(c => c.Id == id)) return NotFound();
        var source = await db.Lessons.Include(l => l.Chapter)
            .SingleOrDefaultAsync(l => l.Id == item && l.Chapter.CourseId == id);
        if (source == null) return NotFound();
        var copy = CourseCopies.CopyLesson(source, source.Chapter);
        copy.Title = "Copy of " + copy.Title[..Math.Min(112, copy.Title.Length)];
        copy.OrderIndex = 1 + await db.Lessons.Where(l => l.ChapterId == source.ChapterId).MaxAsync(l => l.OrderIndex);
        db.Lessons.Add(copy);
        return await SaveAsync(id);
    }

    [HttpPost, CourseWrite]
    public async Task<IActionResult> Move(int id, int chapterId, int item, int position)
    {
        if (!await Editable.AnyAsync(c => c.Id == id) || position < 1) return NotFound();
        if (chapterId == 0)
        {
            var chapters = await db.Chapters.Where(c => c.CourseId == id).OrderBy(c => c.OrderIndex).ThenBy(c => c.Id).ToListAsync();
            var chapter = chapters.FirstOrDefault(c => c.Id == item);
            if (chapter == null || position > chapters.Count) return BadRequest();
            chapters.Remove(chapter);
            chapters.Insert(position - 1, chapter);
            for (int i = 0; i < chapters.Count; i++) chapters[i].OrderIndex = i + 1;
        }
        else
        {
            var lessons = await db.Lessons.Where(l => l.ChapterId == chapterId && l.Chapter.CourseId == id)
                .OrderBy(l => l.OrderIndex).ThenBy(l => l.Id).ToListAsync();
            var lesson = lessons.FirstOrDefault(l => l.Id == item);
            if (lesson == null || position > lessons.Count) return BadRequest();
            lessons.Remove(lesson);
            lessons.Insert(position - 1, lesson);
            for (int i = 0; i < lessons.Count; i++) lessons[i].OrderIndex = i + 1;
        }
        return await SaveAsync(id);
    }

    private async Task<IActionResult> SaveAsync(int id)
    {
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Build), new { id });
    }
}
