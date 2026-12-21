using System.ComponentModel.DataAnnotations;
using eLearning.Models;

namespace eLearning.ViewModels;

public class CourseFormViewModel
{
    [Required]
    public string Title { get; set; } = "";

    [Required]
    public string Description { get; set; } = "";

    public IFormFile? Thumbnail { get; set; }
    public CourseLevel Level { get; set; }
    public int? CategoryId { get; set; }
}

public class ChapterFormViewModel
{
    [Required]
    public string Title { get; set; } = "";

    public string? Description { get; set; }

    [Range(0, int.MaxValue)]
    public int OrderIndex { get; set; }
}

public class LessonFormViewModel : ChapterFormViewModel
{
    public string? Content { get; set; }

    [Url]
    public string? VideoUrl { get; set; }

    public IFormFile? Attachment { get; set; }

    [Range(0, int.MaxValue)]
    public int DurationMinutes { get; set; }
}

public class ReviewViewModel
{
    [Range(1, 5)]
    public int Rating { get; set; }

    public string? Comment { get; set; }
}

public record CourseSummary(int Id, string Title, string? ThumbnailUrl, CourseLevel Level,
    string? TeacherName, string? CategoryName);

public record CourseListViewModel(IReadOnlyList<CourseSummary> Courses, string? Search,
    int? CategoryId, CourseLevel? Level);

public record ChapterSummary(int Id, string Title, IReadOnlyList<LessonSummary> Lessons);

public record LessonSummary(int Id, string Title, int DurationMinutes);

public record CourseDetailsViewModel(CourseSummary Course, string Description,
    IReadOnlyList<ChapterSummary> Chapters, bool IsEnrolled, double? AverageRating);

public record CoursePlayerViewModel(CourseDetailsViewModel Course, Lesson CurrentLesson,
    IReadOnlySet<int> CompletedLessonIds, int LastWatchedSecond);
