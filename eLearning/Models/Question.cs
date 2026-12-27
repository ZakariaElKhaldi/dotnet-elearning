namespace eLearning.Models;

public class Question
{
    public int Id { get; set; }
    public required string Text { get; set; }
    public string? Explanation { get; set; }
    public int Points { get; set; } = 1;
    public int OrderIndex { get; set; }
    public int QuizId { get; set; }
    public Quiz Quiz { get; set; } = null!;
}
