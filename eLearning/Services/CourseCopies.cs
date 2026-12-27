using eLearning.Data;
using eLearning.Models;
using Microsoft.EntityFrameworkCore;

namespace eLearning.Services;

public class CourseCopies(ApplicationDbContext db, Curriculum curriculum)
{
    public static Lesson CopyLesson(Lesson source, Chapter chapter) => new()
    {
        Chapter = chapter, Title = source.Title, Content = source.Content, DurationMinutes = source.DurationMinutes,
        OrderIndex = source.OrderIndex, VideoUrl = source.VideoUrl, AttachmentUrl = source.AttachmentUrl
    };

    public async Task<Course> DraftAsync(Course source, bool revision)
    {
        var outline = await curriculum.LoadAsync(source);
        var copy = new Course
        {
            Title = revision ? source.Title : "Copy of " + source.Title[..Math.Min(112, source.Title.Length)],
            Description = source.Description, Level = source.Level, CategoryId = source.CategoryId,
            TeacherId = source.TeacherId, ThumbnailUrl = source.ThumbnailUrl, ReplacesId = revision ? source.Id : null
        };
        db.Courses.Add(copy);
        var questions = await db.Questions.Where(q => q.Quiz.Chapter.CourseId == source.Id).ToListAsync();
        var answers = await db.Answers.Where(a => a.Question.Quiz.Chapter.CourseId == source.Id).ToListAsync();
        foreach (var part in outline.Sections)
        {
            var chapter = new Chapter { Title = part.Chapter.Title, OrderIndex = part.Chapter.OrderIndex, Course = copy };
            db.Chapters.Add(chapter);
            db.Lessons.AddRange(part.Lessons.Select(l => CopyLesson(l, chapter)));
            foreach (var quiz in part.Quizzes)
            {
                var clone = new Quiz { Chapter = chapter, Title = quiz.Title, PassingScore = quiz.PassingScore };
                db.Quizzes.Add(clone);
                foreach (var q in questions.Where(q => q.QuizId == quiz.Id))
                {
                    var question = new Question { Quiz = clone, Text = q.Text, Points = q.Points,
                        OrderIndex = q.OrderIndex, Explanation = q.Explanation };
                    db.Answers.AddRange(answers.Where(a => a.QuestionId == q.Id).OrderBy(a => a.Id)
                        .Select(a => new Answer { Question = question, Text = a.Text, IsCorrect = a.IsCorrect }));
                }
            }
        }
        await db.SaveChangesAsync();
        return copy;
    }
}
