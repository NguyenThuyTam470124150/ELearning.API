using System.Security.Claims;
using System.Text.RegularExpressions;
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
public class CoursesController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IProgressService _progressService;

    public CoursesController(ApplicationDbContext context, IProgressService progressService)
    {
        _context = context;
        _progressService = progressService;
    }

    private int? TryGetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(raw, out var id) ? id : null;
    }

    private int GetCurrentUserId() =>
        TryGetCurrentUserId() ?? throw new UnauthorizedAccessException("Vui lòng đăng nhập.");

    // UC03: Tìm kiếm, lọc và phân trang khóa học công khai
    [HttpGet]
    public async Task<IActionResult> GetPublishedCourses(
        [FromQuery] string? keyword,
        [FromQuery] int? categoryId,
        [FromQuery] bool? isFree,
        [FromQuery] int? minRating,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 9)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _context.Courses
            .Include(c => c.Instructor)
            .Include(c => c.Category)
            .Include(c => c.Reviews)
            .Include(c => c.Enrollments)
            .Include(c => c.Sections).ThenInclude(s => s.Lessons)
            .Where(c => c.Status == "Published")
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLower();
            query = query.Where(c =>
                c.Title.ToLower().Contains(kw) ||
                c.Description.ToLower().Contains(kw));
        }

        if (categoryId.HasValue)
            query = query.Where(c => c.CategoryId == categoryId.Value);

        if (isFree == true)
            query = query.Where(c => c.Price == 0);
        else if (isFree == false)
            query = query.Where(c => c.Price > 0);

        var allItems = await query
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new
            {
                c.Id,
                c.Title,
                c.Slug,
                c.Description,
                c.ThumbnailUrl,
                c.Price,
                c.DiscountPrice,
                c.Status,
                c.CategoryId,
                CategoryName = c.Category.Name,
                InstructorName = c.Instructor.FullName,
                InstructorAvatar = c.Instructor.AvatarUrl,
                LessonCount = c.Sections.SelectMany(s => s.Lessons).Count(),
                StudentCount = c.Enrollments.Count(e => e.PaymentStatus == "Free" || e.PaymentStatus == "Paid"),
                AverageRating = c.Reviews.Any() ? Math.Round(c.Reviews.Average(r => r.Rating), 1) : 5.0,
                ReviewCount = c.Reviews.Count
            })
            .ToListAsync();

        if (minRating.HasValue)
            allItems = allItems.Where(c => c.AverageRating >= minRating.Value).ToList();

        var totalCount = allItems.Count;
        var pagedItems = allItems.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

        return Ok(new PagedResultDto<object>(pagedItems, page, pageSize, totalCount, totalPages));
    }

    // Chi tiết khóa học công khai (kèm thông tin giáo trình rút gọn & đánh giá)
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetCourseDetail(int id)
    {
        var userId = TryGetCurrentUserId();

        var course = await _context.Courses
            .Include(c => c.Category)
            .Include(c => c.Instructor)
            .Include(c => c.Sections.OrderBy(s => s.OrderIndex))
                .ThenInclude(s => s.Lessons.OrderBy(l => l.OrderIndex))
            .Include(c => c.Sections)
                .ThenInclude(s => s.Quizzes)
            .Include(c => c.Reviews.OrderByDescending(r => r.CreatedAt))
                .ThenInclude(r => r.User)
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException("Không tìm thấy khóa học.");

        var isEnrolled = userId.HasValue && await _context.Enrollments.AnyAsync(e =>
            e.UserId == userId.Value &&
            e.CourseId == id &&
            (e.PaymentStatus == "Free" || e.PaymentStatus == "Paid"));

        return Ok(new
        {
            course.Id,
            course.Title,
            course.Slug,
            course.Description,
            course.ThumbnailUrl,
            course.Price,
            course.DiscountPrice,
            course.Status,
            course.CategoryId,
            CategoryName = course.Category.Name,
            Instructor = new
            {
                course.Instructor.Id,
                course.Instructor.FullName,
                course.Instructor.AvatarUrl,
                course.Instructor.Bio
            },
            IsEnrolled = isEnrolled,
            AverageRating = course.Reviews.Any() ? Math.Round(course.Reviews.Average(r => r.Rating), 1) : 5.0,
            ReviewCount = course.Reviews.Count,
            Sections = course.Sections.Select(s => new
            {
                s.Id,
                s.Title,
                s.OrderIndex,
                Lessons = s.Lessons.Select(l => new
                {
                    l.Id,
                    l.Title,
                    l.DurationSeconds,
                    l.IsPreview,
                    VideoUrl = (isEnrolled || l.IsPreview) ? l.VideoUrl : null
                }),
                Quizzes = s.Quizzes.Select(q => new
                {
                    q.Id,
                    q.Title,
                    q.DurationMinutes,
                    q.PassScore
                })
            }),
            Reviews = course.Reviews.Select(r => new
            {
                r.Id,
                r.Rating,
                r.Comment,
                r.CreatedAt,
                UserName = r.User.FullName,
                UserAvatar = r.User.AvatarUrl
            })
        });
    }

    // UC05: Truy xuất giáo trình học tập đầy đủ (bảo vệ chặt quyền ghi danh)
    [HttpGet("{id:int}/curriculum")]
    [Authorize]
    public async Task<IActionResult> GetCurriculum(int id)
    {
        var userId = GetCurrentUserId();
        var userRole = User.FindFirstValue(ClaimTypes.Role);

        var course = await _context.Courses
            .Include(c => c.Instructor)
            .Include(c => c.Sections.OrderBy(s => s.OrderIndex))
                .ThenInclude(s => s.Lessons.OrderBy(l => l.OrderIndex))
            .Include(c => c.Sections)
                .ThenInclude(s => s.Quizzes)
                    .ThenInclude(q => q.Questions)
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException("Không tìm thấy khóa học.");

        var enrollment = await _context.Enrollments.FirstOrDefaultAsync(e =>
            e.UserId == userId &&
            e.CourseId == id &&
            (e.PaymentStatus == "Free" || e.PaymentStatus == "Paid"));

        var isOwnerOrAdmin = course.InstructorId == userId || userRole == "Admin";
        if (enrollment == null && !isOwnerOrAdmin)
            return StatusCode(403, new { message = "Bạn cần đăng ký hoặc thanh toán khóa học này để xem bài giảng." });

        var completedIds = enrollment != null
            ? await _progressService.GetCompletedLessonIdsAsync(userId, id)
            : new List<int>();

        return Ok(new
        {
            ProgressPercent = enrollment?.ProgressPercent ?? 0,
            CompletedLessonIds = completedIds,
            Course = new
            {
                course.Id,
                course.Title,
                InstructorName = course.Instructor.FullName,
                Sections = course.Sections.Select(s => new
                {
                    s.Id,
                    s.Title,
                    s.OrderIndex,
                    Lessons = s.Lessons.Select(l => new
                    {
                        l.Id,
                        l.Title,
                        l.VideoUrl,
                        l.DocumentUrl,
                        l.DocumentName,
                        l.DurationSeconds,
                        l.OrderIndex
                    }),
                    Quizzes = s.Quizzes.Select(q => new
                    {
                        q.Id,
                        q.Title,
                        q.DurationMinutes,
                        q.PassScore,
                        QuestionCount = q.Questions.Count
                    })
                })
            }
        });
    }

    // UC08: Giảng viên xem danh sách khóa học của mình & thống kê (UC11)
    [HttpGet("my-teaching")]
    [Authorize(Roles = "Instructor,Admin")]
    public async Task<IActionResult> GetMyTeachingCourses()
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");

        var query = _context.Courses
            .Include(c => c.Category)
            .Include(c => c.Enrollments)
            .Include(c => c.Sections).ThenInclude(s => s.Lessons)
            .Include(c => c.Sections).ThenInclude(s => s.Quizzes)
            .AsQueryable();

        if (!isAdmin)
            query = query.Where(c => c.InstructorId == userId);

        var courses = await query
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new
            {
                c.Id,
                c.Title,
                c.Slug,
                c.ThumbnailUrl,
                c.Price,
                c.DiscountPrice,
                c.Status,
                c.RejectionReason,
                c.CategoryId,
                CategoryName = c.Category.Name,
                LessonCount = c.Sections.SelectMany(s => s.Lessons).Count(),
                QuizCount = c.Sections.SelectMany(s => s.Quizzes).Count(),
                StudentCount = c.Enrollments.Count(e => e.PaymentStatus == "Free" || e.PaymentStatus == "Paid"),
                Revenue = c.Enrollments
                    .Where(e => e.PaymentStatus == "Paid")
                    .Sum(e => (decimal?)e.PaidAmount) ?? 0,
                AverageProgress = c.Enrollments.Any()
                    ? Math.Round(c.Enrollments.Average(e => e.ProgressPercent), 1)
                    : 0,
                Sections = c.Sections.OrderBy(s => s.OrderIndex).Select(s => new
                {
                    s.Id,
                    s.Title,
                    s.OrderIndex,
                    Lessons = s.Lessons.OrderBy(l => l.OrderIndex).Select(l => new { l.Id, l.Title, l.VideoUrl, l.DocumentName }),
                    Quizzes = s.Quizzes.Select(q => new { q.Id, q.Title, q.DurationMinutes, q.PassScore })
                })
            })
            .ToListAsync();

        return Ok(courses);
    }

    // UC08: Tạo khóa học mới (dùng DTO, gán InstructorId từ JWT - chống Mass Assignment)
    [HttpPost]
    [Authorize(Roles = "Instructor,Admin")]
    public async Task<IActionResult> CreateCourse([FromBody] CreateCourseDto dto)
    {
        var userId = GetCurrentUserId();

        if (!await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId))
            return BadRequest(new { message = "Danh mục khóa học không tồn tại." });

        var slug = GenerateSlug(dto.Title);
        if (await _context.Courses.AnyAsync(c => c.Slug == slug))
            slug = $"{slug}-{Random.Shared.Next(1000, 9999)}";

        var course = new Course
        {
            Title = dto.Title.Trim(),
            Slug = slug,
            Description = dto.Description.Trim(),
            ThumbnailUrl = string.IsNullOrWhiteSpace(dto.ThumbnailUrl)
                ? "https://images.unsplash.com/photo-1516321318423-f06f85e504b3?auto=format&fit=crop&w=900&q=80"
                : dto.ThumbnailUrl.Trim(),
            Price = dto.Price,
            DiscountPrice = dto.DiscountPrice,
            CategoryId = dto.CategoryId,
            InstructorId = userId,
            Status = "Pending"
        };

        _context.Courses.Add(course);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetCourseDetail), new { id = course.Id }, new
        {
            course.Id,
            course.Title,
            course.Slug,
            course.Status
        });
    }

    // UC08: Cập nhật khóa học (kiểm tra quyền sở hữu)
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Instructor,Admin")]
    public async Task<IActionResult> UpdateCourse(int id, [FromBody] UpdateCourseDto dto)
    {
        var userId = GetCurrentUserId();
        var course = await _context.Courses.FindAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy khóa học.");

        if (course.InstructorId != userId && !User.IsInRole("Admin"))
            return Forbid();

        course.Title = dto.Title.Trim();
        course.Description = dto.Description.Trim();
        if (!string.IsNullOrWhiteSpace(dto.ThumbnailUrl)) course.ThumbnailUrl = dto.ThumbnailUrl.Trim();
        course.Price = dto.Price;
        course.DiscountPrice = dto.DiscountPrice;
        course.CategoryId = dto.CategoryId;
        course.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return Ok(new { message = "Cập nhật khóa học thành công.", course.Id });
    }

    // UC09: Thêm chương (Section) vào khóa học
    [HttpPost("{courseId:int}/sections")]
    [Authorize(Roles = "Instructor,Admin")]
    public async Task<IActionResult> AddSection(int courseId, [FromBody] CreateSectionDto dto)
    {
        var userId = GetCurrentUserId();
        var course = await _context.Courses.FindAsync(courseId)
            ?? throw new KeyNotFoundException("Không tìm thấy khóa học.");

        if (course.InstructorId != userId && !User.IsInRole("Admin"))
            return Forbid();

        var section = new Section
        {
            CourseId = courseId,
            Title = dto.Title.Trim(),
            OrderIndex = dto.OrderIndex > 0 ? dto.OrderIndex : await _context.Sections.CountAsync(s => s.CourseId == courseId) + 1
        };

        _context.Sections.Add(section);
        await _context.SaveChangesAsync();
        return StatusCode(201, new { section.Id, section.Title, section.OrderIndex });
    }

    // UC09: Thêm bài học (Lesson) vào chương
    [HttpPost("sections/{sectionId:int}/lessons")]
    [Authorize(Roles = "Instructor,Admin")]
    public async Task<IActionResult> AddLesson(int sectionId, [FromBody] CreateLessonDto dto)
    {
        var userId = GetCurrentUserId();
        var section = await _context.Sections
            .Include(s => s.Course)
            .FirstOrDefaultAsync(s => s.Id == sectionId)
            ?? throw new KeyNotFoundException("Không tìm thấy chương học.");

        if (section.Course.InstructorId != userId && !User.IsInRole("Admin"))
            return Forbid();

        var lesson = new Lesson
        {
            SectionId = sectionId,
            Title = dto.Title.Trim(),
            VideoUrl = dto.VideoUrl.Trim(),
            DocumentUrl = dto.DocumentUrl?.Trim(),
            DocumentName = dto.DocumentName?.Trim(),
            DurationSeconds = dto.DurationSeconds,
            IsPreview = dto.IsPreview,
            OrderIndex = dto.OrderIndex > 0 ? dto.OrderIndex : await _context.Lessons.CountAsync(l => l.SectionId == sectionId) + 1
        };

        _context.Lessons.Add(lesson);
        await _context.SaveChangesAsync();
        return StatusCode(201, new { lesson.Id, lesson.Title, lesson.VideoUrl, lesson.OrderIndex });
    }

    // UC07: Đánh giá sao & nhận xét khóa học
    [HttpPost("{courseId:int}/reviews")]
    [Authorize]
    public async Task<IActionResult> UpsertReview(int courseId, [FromBody] CreateReviewDto dto)
    {
        var userId = GetCurrentUserId();
        var isEnrolled = await _context.Enrollments.AnyAsync(e =>
            e.UserId == userId &&
            e.CourseId == courseId &&
            (e.PaymentStatus == "Free" || e.PaymentStatus == "Paid"));

        if (!isEnrolled)
            return StatusCode(403, new { message = "Bạn cần ghi danh khóa học trước khi đánh giá." });

        var existing = await _context.Reviews
            .FirstOrDefaultAsync(r => r.UserId == userId && r.CourseId == courseId);

        if (existing != null)
        {
            existing.Rating = dto.Rating;
            existing.Comment = dto.Comment.Trim();
            existing.CreatedAt = DateTime.UtcNow;
        }
        else
        {
            _context.Reviews.Add(new Review
            {
                UserId = userId,
                CourseId = courseId,
                Rating = dto.Rating,
                Comment = dto.Comment.Trim()
            });
        }

        await _context.SaveChangesAsync();
        return Ok(new { message = "Cảm ơn bạn đã gửi đánh giá khóa học!" });
    }

    // UC07: Lấy danh sách thảo luận Q&A dưới bài học
    [HttpGet("lessons/{lessonId:int}/comments")]
    [Authorize]
    public async Task<IActionResult> GetLessonComments(int lessonId)
    {
        var comments = await _context.LessonComments
            .Include(c => c.User)
            .Include(c => c.Replies).ThenInclude(r => r.User)
            .Where(c => c.LessonId == lessonId && c.ParentCommentId == null)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new
            {
                c.Id,
                c.Content,
                c.CreatedAt,
                UserName = c.User.FullName,
                UserRole = c.User.Role,
                UserAvatar = c.User.AvatarUrl,
                Replies = c.Replies.OrderBy(r => r.CreatedAt).Select(r => new
                {
                    r.Id,
                    r.Content,
                    r.CreatedAt,
                    UserName = r.User.FullName,
                    UserRole = r.User.Role,
                    UserAvatar = r.User.AvatarUrl
                })
            })
            .ToListAsync();

        return Ok(comments);
    }

    // UC07: Gửi câu hỏi hoặc phản hồi Q&A
    [HttpPost("lessons/{lessonId:int}/comments")]
    [Authorize]
    public async Task<IActionResult> AddLessonComment(int lessonId, [FromBody] CreateCommentDto dto)
    {
        var userId = GetCurrentUserId();
        var lesson = await _context.Lessons
            .Include(l => l.Section).ThenInclude(s => s.Course)
            .FirstOrDefaultAsync(l => l.Id == lessonId)
            ?? throw new KeyNotFoundException("Không tìm thấy bài học.");

        var isAllowed = lesson.Section.Course.InstructorId == userId ||
                        User.IsInRole("Admin") ||
                        await _context.Enrollments.AnyAsync(e =>
                            e.UserId == userId &&
                            e.CourseId == lesson.Section.CourseId &&
                            (e.PaymentStatus == "Free" || e.PaymentStatus == "Paid"));

        if (!isAllowed)
            return StatusCode(403, new { message = "Bạn không có quyền thảo luận trong bài học này." });

        var comment = new LessonComment
        {
            LessonId = lessonId,
            UserId = userId,
            ParentCommentId = dto.ParentCommentId,
            Content = dto.Content.Trim()
        };

        _context.LessonComments.Add(comment);
        await _context.SaveChangesAsync();

        var user = await _context.Users.FindAsync(userId);
        return StatusCode(201, new
        {
            comment.Id,
            comment.Content,
            comment.CreatedAt,
            comment.ParentCommentId,
            UserName = user?.FullName,
            UserRole = user?.Role,
            UserAvatar = user?.AvatarUrl
        });
    }

    private static string GenerateSlug(string text)
    {
        var slug = text.ToLowerInvariant().Trim();
        slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
        slug = Regex.Replace(slug, @"\s+", "-");
        return string.IsNullOrWhiteSpace(slug) ? $"course-{Guid.NewGuid():N}"[..14] : slug;
    }
}
