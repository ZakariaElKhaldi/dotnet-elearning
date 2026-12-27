using System.ComponentModel.DataAnnotations;
using eLearning.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace eLearning.ViewModels;

public class CourseFormViewModel
{
    [Required, StringLength(120)]
    public string Title { get; set; } = "";
    [Required, StringLength(3000)]
    public string Description { get; set; } = "";
    [EnumDataType(typeof(CourseLevel))]
    public CourseLevel Level { get; set; }
    [Required, Display(Name = "Category")]
    public int? CategoryId { get; set; }
    public IFormFile? Cover { get; set; }
    [BindNever]
    public List<Category> Categories { get; set; } = [];
}

public class ChapterFormViewModel
{
    [Required, StringLength(120)]
    public string Title { get; set; } = "";
    [Display(Name = "Position"), Range(1, 10000)]
    public int OrderIndex { get; set; } = 1;
}

public class LessonFormViewModel : ChapterFormViewModel, IValidatableObject
{
    public IFormFile? Video { get; set; }
    public IFormFile? Resource { get; set; }
    [BindNever] public bool HasVideo { get; set; }
    [BindNever] public bool HasResource { get; set; }
    public bool RemoveVideo { get; set; }
    public bool RemoveResource { get; set; }
    [StringLength(40000)]
    public string? Content { get; set; }
    [StringLength(2000), Display(Name = "Video URL")]
    public string? VideoUrl { get; set; }
    [StringLength(2000), Display(Name = "Resource URL")]
    public string? AttachmentUrl { get; set; }
    [Range(1, 1440), Display(Name = "Minutes")]
    public int DurationMinutes { get; set; } = 5;

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {

        foreach (var link in new[] { VideoUrl, AttachmentUrl })
            if (link != null && (!Uri.TryCreate(link, UriKind.Absolute, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo)))
                yield return new("Use full HTTPS links with no embedded credentials.");
    }
}

public class ReviewViewModel
{
    [Range(1, 5)]
    public int Rating { get; set; }
    [StringLength(1000)]
    public string? Comment { get; set; }
}

public record CourseListViewModel(List<Course> Courses, List<Category> Categories, string? Search,
    int? CategoryId, CourseLevel? Level, int Page, int Total, HashSet<int> Saved);

public record Section(Chapter Chapter, List<Lesson> Lessons, List<Quiz> Quizzes);
public record Step(int? LessonId, int? QuizId, string Title);
public record Outline(Course Course, List<Section> Sections)
{
    public List<Step> Steps => Sections.SelectMany(s =>
        s.Lessons.Select(l => new Step(l.Id, null, l.Title))
        .Concat(s.Quizzes.Select(q => new Step(null, q.Id, q.Title)))).ToList();

    public bool Ready => Sections.Count > 0 && Sections.All(s => s.Lessons.Count > 0);
}

public record CourseDetailsViewModel(Outline Outline, bool Enrolled, List<Review> Reviews, bool Saved, List<Course> Related);
public record Progress(HashSet<int> Lessons, HashSet<int> Quizzes)
{
    public bool Done(Step step) => step.LessonId is int id ? Lessons.Contains(id) : Quizzes.Contains(step.QuizId!.Value);
}

public record Player(Outline Outline, Progress Progress, Step Current, Lesson? Lesson,
    Quiz? Quiz, List<QuizQuestion> Questions, List<QuizAttempt> Attempts, Certificate? Certificate,
    Review? Review, int Seconds, string? Note, List<string> Hints, bool Preview = false);
