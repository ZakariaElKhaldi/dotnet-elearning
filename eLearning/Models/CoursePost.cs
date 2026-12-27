namespace eLearning.Models;

public class CoursePost
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public required string Body { get; set; }
    public bool Announcement { get; set; }
    public string? Reply { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
