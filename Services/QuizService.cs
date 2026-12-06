using ELearning.API.Data;
using ELearning.API.Models.DTOs;
using ELearning.API.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace ELearning.API.Services;

public interface IQuizService
{
    Task<QuizResultDto> SubmitQuizAsync(int userId, int quizId, SubmitQuizDto dto);
}

public class QuizService : IQuizService
{
    private readonly ApplicationDbContext _context;

    public QuizService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<QuizResultDto> SubmitQuizAsync(int userId, int quizId, SubmitQuizDto dto)
    {
        var quiz = await _context.Quizzes
            .Include(q => q.Section)
            .Include(q => q.Questions)
            .FirstOrDefaultAsync(q => q.Id == quizId)
            ?? throw new KeyNotFoundException("Không tìm thấy bài kiểm tra.");

        var isEnrolled = await _context.Enrollments.AnyAsync(e =>
            e.UserId == userId &&
            e.CourseId == quiz.Section.CourseId &&
            (e.PaymentStatus == "Free" || e.PaymentStatus == "Paid"));

        if (!isEnrolled)
            throw new UnauthorizedAccessException("Bạn cần đăng ký khóa học để làm bài kiểm tra này.");

        int totalQuestions = quiz.Questions.Count;
        if (totalQuestions == 0)
            throw new InvalidOperationException("Bài kiểm tra chưa có câu hỏi nào.");

        var answerMap = dto.Answers
            .GroupBy(a => a.QuestionId)
            .ToDictionary(g => g.Key, g => g.Last().SelectedOption?.Trim().ToUpperInvariant() ?? "");

        int correctCount = 0;
        foreach (var question in quiz.Questions)
        {
            if (answerMap.TryGetValue(question.Id, out var selected) &&
                string.Equals(selected, question.CorrectOption, StringComparison.OrdinalIgnoreCase))
            {
                correctCount++;
            }
        }

        double score = Math.Round((double)correctCount / totalQuestions * 10.0, 2);
        bool isPassed = score >= quiz.PassScore;

        var attempt = new QuizAttempt
        {
            UserId = userId,
            QuizId = quiz.Id,
            Score = score,
            CorrectCount = correctCount,
            TotalQuestions = totalQuestions,
            IsPassed = isPassed,
            SubmittedAt = DateTime.UtcNow
        };

        _context.QuizAttempts.Add(attempt);
        await _context.SaveChangesAsync();

        return new QuizResultDto(
            attempt.Id, quiz.Id, attempt.Score, attempt.CorrectCount,
            attempt.TotalQuestions, attempt.IsPassed, quiz.PassScore, attempt.SubmittedAt
        );
    }
}
