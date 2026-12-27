namespace eLearning.Models;

public class Course
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required string Description { get; set; }
    public string? ThumbnailUrl { get; set; }
    public string? Feedback { get; set; }
    public int? ReplacesId { get; set; }
    public CourseLevel Level { get; set; }
    public CourseStatus Status { get; set; }
    public string StatusLabel => Status switch
    {
        CourseStatus.PendingApproval => "In review",
        CourseStatus.Rejected => "Edits requested",
        _ => Status.ToString()
    };
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public int? TeacherId { get; set; }
    public User? Teacher { get; set; }
    public int? CategoryId { get; set; }
    public Category? Category { get; set; }
}
