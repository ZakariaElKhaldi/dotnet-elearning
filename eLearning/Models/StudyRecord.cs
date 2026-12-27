using Microsoft.EntityFrameworkCore;

namespace eLearning.Models;

[PrimaryKey(nameof(UserId), nameof(CourseId))]
public class StudyRecord
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public bool Saved { get; set; }
    public DateTime? ViewedAt { get; set; }
    public DateTime? StudiedAt { get; set; }
    public int? LessonId { get; set; }
    public int? QuizId { get; set; }
}
