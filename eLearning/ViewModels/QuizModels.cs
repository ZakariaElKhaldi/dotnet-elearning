using System.ComponentModel.DataAnnotations;

namespace eLearning.ViewModels;

public class QuizFormViewModel
{
    [Required]
    public string Title { get; set; } = "";

    public string? Description { get; set; }

    [Range(0, 100)]
    public int PassingScore { get; set; } = 70;

    [Range(1, int.MaxValue)]
    public int? TimeLimitMinutes { get; set; }

    [Range(1, int.MaxValue)]
    public int? MaxAttempts { get; set; }

    [MinLength(1)]
    public List<QuestionFormViewModel> Questions { get; set; } = [];
}

public class QuestionFormViewModel : IValidatableObject
{
    [Required]
    public string Text { get; set; } = "";

    [Range(1, int.MaxValue)]
    public int Points { get; set; } = 1;

    [MinLength(2)]
    public List<string> Answers { get; set; } = [];

    public int CorrectAnswerIndex { get; set; } = -1;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Answers.Any(string.IsNullOrWhiteSpace))
            yield return new ValidationResult("Enter text for every answer.", [nameof(Answers)]);

        if (CorrectAnswerIndex < 0 || CorrectAnswerIndex >= Answers.Count)
            yield return new ValidationResult("Select the correct answer.", [nameof(CorrectAnswerIndex)]);
    }
}

public record AnswerOption(int Id, string Text);

public record QuizQuestion(int Id, string Text, int Points, IReadOnlyList<AnswerOption> Answers);

public record TakeQuizViewModel(int AttemptId, string Title, DateTime? Deadline,
    IReadOnlyList<QuizQuestion> Questions);

public record QuizResultViewModel(int AttemptId, decimal Score, bool IsPassed, int PassingScore);
