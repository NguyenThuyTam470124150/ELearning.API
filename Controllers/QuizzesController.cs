using System.Security.Claims;
using ELearning.API.Data;
using ELearning.API.Models.DTOs;
using ELearning.API.Models.Entities;
using ELearning.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class QuizzesController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IQuizService _quizService;

    public QuizzesController(ApplicationDbContext context, IQuizService quizService)
    {
        _context = context;
        _quizService = quizService;
    }

    private int GetCurrentUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException());

    // UC06: Lấy đề thi (KHÔNG trả về CorrectOption cho học viên để chống gian lận)
    [HttpGet("{quizId:int}")]
    public async Task<IActionResult> GetQuiz(int quizId)
    {
        var userId = GetCurrentUserId();
        var quiz = await _context.Quizzes
            .Include(q => q.Section).ThenInclude(s => s.Course)
            .Include(q => q.Questions)
            .FirstOrDefaultAsync(q => q.Id == quizId)
            ?? throw new KeyNotFoundException("Không tìm thấy bài kiểm tra.");

        var isAllowed = quiz.Section.Course.InstructorId == userId ||
                        User.IsInRole("Admin") ||
                        await _context.Enrollments.AnyAsync(e =>
                            e.UserId == userId &&
                            e.CourseId == quiz.Section.CourseId &&
                            (e.PaymentStatus == "Free" || e.PaymentStatus == "Paid"));

        if (!isAllowed)
            return StatusCode(403, new { message = "Bạn cần ghi danh khóa học để làm bài kiểm tra này." });

        var attempts = await _context.QuizAttempts
            .Where(a => a.QuizId == quizId && a.UserId == userId)
            .OrderByDescending(a => a.SubmittedAt)
            .Select(a => new
            {
                a.Id,
                a.Score,
                a.CorrectCount,
                a.TotalQuestions,
                a.IsPassed,
                a.SubmittedAt
            })
            .ToListAsync();

        return Ok(new
        {
            quiz.Id,
            quiz.Title,
            quiz.DurationMinutes,
            quiz.PassScore,
            CourseId = quiz.Section.CourseId,
            Questions = quiz.Questions.Select(q => new
            {
                q.Id,
                q.Content,
                q.OptionA,
                q.OptionB,
                q.OptionC,
                q.OptionD
            }),
            Attempts = attempts
        });
    }

    // UC06: Nộp bài và chấm điểm tự động
    [HttpPost("{quizId:int}/submit")]
    public async Task<IActionResult> SubmitQuiz(int quizId, [FromBody] SubmitQuizDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _quizService.SubmitQuizAsync(userId, quizId, dto);
        return Ok(result);
    }

    // UC10: Giảng viên tạo Quiz cho một Section
    [HttpPost("sections/{sectionId:int}")]
    [Authorize(Roles = "Instructor,Admin")]
    public async Task<IActionResult> CreateQuiz(int sectionId, [FromBody] CreateQuizDto dto)
    {
        var userId = GetCurrentUserId();
        var section = await _context.Sections
            .Include(s => s.Course)
            .FirstOrDefaultAsync(s => s.Id == sectionId)
            ?? throw new KeyNotFoundException("Không tìm thấy chương học.");

        if (section.Course.InstructorId != userId && !User.IsInRole("Admin"))
            return Forbid();

        var quiz = new Quiz
        {
            SectionId = sectionId,
            Title = dto.Title.Trim(),
            DurationMinutes = dto.DurationMinutes,
            PassScore = dto.PassScore
        };

        _context.Quizzes.Add(quiz);
        await _context.SaveChangesAsync();
        return StatusCode(201, new { quiz.Id, quiz.Title, quiz.DurationMinutes, quiz.PassScore });
    }

    // UC10: Giảng viên thêm câu hỏi vào Quiz
    [HttpPost("{quizId:int}/questions")]
    [Authorize(Roles = "Instructor,Admin")]
    public async Task<IActionResult> AddQuestion(int quizId, [FromBody] CreateQuestionDto dto)
    {
        var userId = GetCurrentUserId();
        var quiz = await _context.Quizzes
            .Include(q => q.Section).ThenInclude(s => s.Course)
            .FirstOrDefaultAsync(q => q.Id == quizId)
            ?? throw new KeyNotFoundException("Không tìm thấy bài kiểm tra.");

        if (quiz.Section.Course.InstructorId != userId && !User.IsInRole("Admin"))
            return Forbid();

        var question = new Question
        {
            QuizId = quizId,
            Content = dto.Content.Trim(),
            OptionA = dto.OptionA.Trim(),
            OptionB = dto.OptionB.Trim(),
            OptionC = dto.OptionC.Trim(),
            OptionD = dto.OptionD.Trim(),
            CorrectOption = dto.CorrectOption.ToUpperInvariant()
        };

        _context.Questions.Add(question);
        await _context.SaveChangesAsync();
        return StatusCode(201, new { question.Id, question.Content, question.CorrectOption });
    }
}
