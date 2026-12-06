using ELearning.API.Data;
using ELearning.API.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace ELearning.API.Services;

public interface IProgressService
{
    Task<double> MarkLessonAsCompletedAsync(int userId, int lessonId);
    Task<List<int>> GetCompletedLessonIdsAsync(int userId, int courseId);
}

public class ProgressService : IProgressService
{
    private readonly ApplicationDbContext _context;

    public ProgressService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<double> MarkLessonAsCompletedAsync(int userId, int lessonId)
    {
        var lesson = await _context.Lessons
            .Include(l => l.Section)
            .FirstOrDefaultAsync(l => l.Id == lessonId)
            ?? throw new KeyNotFoundException("Không tìm thấy bài học.");

        var enrollment = await _context.Enrollments
            .FirstOrDefaultAsync(e =>
                e.UserId == userId &&
                e.CourseId == lesson.Section.CourseId &&
                (e.PaymentStatus == "Free" || e.PaymentStatus == "Paid"))
            ?? throw new UnauthorizedAccessException("Học viên chưa đăng ký hoặc chưa hoàn tất thanh toán khóa học này.");

        var progress = await _context.LessonProgresses
            .FirstOrDefaultAsync(lp => lp.EnrollmentId == enrollment.Id && lp.LessonId == lessonId);

        if (progress == null)
        {
            _context.LessonProgresses.Add(new LessonProgress
            {
                EnrollmentId = enrollment.Id,
                LessonId = lessonId,
                IsCompleted = true,
                CompletedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();
        }
        else if (!progress.IsCompleted)
        {
            progress.IsCompleted = true;
            progress.CompletedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        int totalLessons = await _context.Lessons
            .CountAsync(l => l.Section.CourseId == enrollment.CourseId);

        int completedLessons = await _context.LessonProgresses
            .CountAsync(lp => lp.EnrollmentId == enrollment.Id && lp.IsCompleted);

        enrollment.ProgressPercent = totalLessons > 0
            ? Math.Round((double)completedLessons / totalLessons * 100, 2)
            : 0;

        await _context.SaveChangesAsync();
        return enrollment.ProgressPercent;
    }

    public async Task<List<int>> GetCompletedLessonIdsAsync(int userId, int courseId)
    {
        var enrollment = await _context.Enrollments
            .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId);

        if (enrollment == null) return new List<int>();

        return await _context.LessonProgresses
            .Where(lp => lp.EnrollmentId == enrollment.Id && lp.IsCompleted)
            .Select(lp => lp.LessonId)
            .ToListAsync();
    }
}
