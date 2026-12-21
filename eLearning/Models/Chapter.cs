namespace eLearning.Models;

public class Chapter
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public int OrderIndex { get; set; }
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
}
