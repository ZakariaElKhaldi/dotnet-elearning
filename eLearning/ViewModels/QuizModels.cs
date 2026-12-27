using System.ComponentModel.DataAnnotations;

namespace eLearning.ViewModels;

public class QuizFormViewModel
{
    [Required, StringLength(120)]
    public string Title { get; set; } = "";
    [Range(1, 100), Display(Name = "Passing score (%)")]
    public int PassingScore { get; set; } = 70;
    [MinLength(1), MaxLength(30)]
    public List<QuestionFormViewModel> Questions { get; set; } = [];
}

public class QuestionFormViewModel : IValidatableObject
{
    [Required, StringLength(500)]
    public string Text { get; set; } = "";
    [StringLength(600)]
    public string? Explanation { get; set; }
    [MinLength(2), MaxLength(4)]
    public List<string> Answers { get; set; } = ["", ""];
    public int CorrectAnswerIndex { get; set; } = -1;

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Answers.Any(a => string.IsNullOrWhiteSpace(a) || a.Length > 300)
            || Answers.Select(a => a?.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != Answers.Count)
            yield return new("Use distinct answers up to 300 characters each.");
        if (CorrectAnswerIndex < 0 || CorrectAnswerIndex >= Answers.Count)
            yield return new("Select one correct answer per question.");
    }
}

public record AnswerOption(int Id, string Text);
public record QuizQuestion(int Id, string Text, IReadOnlyList<AnswerOption> Answers);
