namespace eLearning.Models;

public class Lesson
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public string? Content { get; set; }
    public string? VideoUrl { get; set; }
    public string? AttachmentUrl { get; set; }
    public int DurationMinutes { get; set; }
    public int OrderIndex { get; set; }
    public int ChapterId { get; set; }
    public Chapter Chapter { get; set; } = null!;
}
