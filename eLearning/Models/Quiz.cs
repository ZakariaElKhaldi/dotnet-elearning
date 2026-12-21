namespace eLearning.Models;

public class Quiz
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public int PassingScore { get; set; } = 70;
    public int? TimeLimitMinutes { get; set; }
    public int? MaxAttempts { get; set; }
    public int ChapterId { get; set; }
    public Chapter Chapter { get; set; } = null!;
}
