using eLearning.Data;
using eLearning.Models;
using eLearning.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace eLearning.Services;

public class Assessment(ApplicationDbContext db)
{
    public Task<List<QuizQuestion>> QuestionsAsync(int quizId) =>
        db.Questions.Where(q => q.QuizId == quizId).OrderBy(q => q.OrderIndex)
            .Select(q => new QuizQuestion(q.Id, q.Text, db.Answers.Where(a => a.QuestionId == q.Id)
                .OrderBy(a => a.Id).Select(a => new AnswerOption(a.Id, a.Text)).ToList()))
            .ToListAsync();

    public async Task<QuizAttempt?> GradeAsync(Quiz quiz, int userId, Dictionary<int, int> choices)
    {
        var questions = await db.Questions.Where(q => q.QuizId == quiz.Id).ToListAsync();
        if (choices.Count != questions.Count || questions.Count == 0) return null;
        var options = await db.Answers.Where(a => a.Question.QuizId == quiz.Id).ToDictionaryAsync(a => a.Id);
        var responses = new List<StudentAnswer>();
        var attempt = new QuizAttempt { QuizId = quiz.Id, UserId = userId, FinishedAt = DateTime.UtcNow };
        var earned = 0;
        foreach (var question in questions)
        {
            if (!choices.TryGetValue(question.Id, out var id) || !options.TryGetValue(id, out var answer)
                || answer.QuestionId != question.Id) return null;
            if (answer.IsCorrect) earned += question.Points;
            responses.Add(new StudentAnswer { QuizAttempt = attempt, QuestionId = question.Id, AnswerId = id });
        }

        var percentage = 100m * earned / questions.Sum(q => q.Points);
        attempt.Score = Math.Round(percentage, 2);
        attempt.IsPassed = percentage >= quiz.PassingScore;
        db.StudentAnswers.AddRange(responses);
        await db.SaveChangesAsync();
        return attempt;
    }

    public async Task<bool> SetQuizAsync(int chapterId, int item, QuizFormViewModel input)
    {
        var quiz = item == 0 ? new Quiz { Title = "", ChapterId = chapterId }
            : await db.Quizzes.SingleOrDefaultAsync(q => q.Id == item && q.ChapterId == chapterId);
        if (quiz == null) return false;
        quiz.Title = input.Title.Trim();
        quiz.PassingScore = input.PassingScore;
        if (item == 0) db.Quizzes.Add(quiz);
        else await db.Questions.Where(q => q.QuizId == item).ExecuteDeleteAsync();
        for (int index = 0; index < input.Questions.Count; index++)
        {
            var row = input.Questions[index];
            var question = new Question { Text = row.Text.Trim(), Explanation = row.Explanation?.Trim(), OrderIndex = index + 1, Quiz = quiz };
            db.Answers.AddRange(row.Answers.Select((text, i) => new Answer
            {
                Question = question, Text = text.Trim(), IsCorrect = i == row.CorrectAnswerIndex
            }));
        }
        return true;
    }
}
