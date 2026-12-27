namespace eLearning.Models;

public class LessonProgress
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int LessonId { get; set; }
    public Lesson Lesson { get; set; } = null!;
    public bool IsCompleted { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? Note { get; set; }
    public int LastWatchedSecond { get; set; }
}
