using ELearning.API.Data;
using ELearning.API.Models.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public AdminController(ApplicationDbContext context)
    {
        _context = context;
    }

    // UC14: Báo cáo thống kê tổng quan hệ thống
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboardStats()
    {
        var totalStudents = await _context.Users.CountAsync(u => u.Role == "Student");
        var totalInstructors = await _context.Users.CountAsync(u => u.Role == "Instructor");
        var pendingInstructors = await _context.Users.CountAsync(u => u.InstructorRequestStatus == "Pending");
        var publishedCourses = await _context.Courses.CountAsync(c => c.Status == "Published");
        var pendingCourses = await _context.Courses.CountAsync(c => c.Status == "Pending");
        var totalEnrollments = await _context.Enrollments.CountAsync(e => e.PaymentStatus == "Free" || e.PaymentStatus == "Paid");
        var totalRevenue = await _context.PaymentTransactions
            .Where(t => t.Status == "Success")
            .SumAsync(t => (decimal?)t.Amount) ?? 0;

        var pendingCourseList = await _context.Courses
            .Include(c => c.Instructor)
            .Include(c => c.Category)
            .Where(c => c.Status == "Pending")
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new
            {
                c.Id,
                c.Title,
                c.Price,
                c.CreatedAt,
                CategoryName = c.Category.Name,
                InstructorName = c.Instructor.FullName
            })
            .ToListAsync();

        return Ok(new
        {
            totalStudents,
            totalInstructors,
            pendingInstructors,
            publishedCourses,
            pendingCourses,
            totalEnrollments,
            totalRevenue,
            pendingCourseList
        });
    }

    // UC12: Danh sách người dùng có phân trang & tìm kiếm
    [HttpGet("users")]
    public async Task<IActionResult> GetUsers([FromQuery] string? keyword, [FromQuery] string? role, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _context.Users.AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLower();
            query = query.Where(u => u.FullName.ToLower().Contains(kw) || u.Email.ToLower().Contains(kw));
        }

        if (!string.IsNullOrWhiteSpace(role))
            query = query.Where(u => u.Role == role);

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Email,
                u.Role,
                u.InstructorRequestStatus,
                u.IsActive,
                u.CreatedAt
            })
            .ToListAsync();

        var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);
        return Ok(new PagedResultDto<object>(items, page, pageSize, totalCount, totalPages));
    }

    // UC12: Khóa / Mở khóa tài khoản
    [HttpPut("users/{id:int}/status")]
    public async Task<IActionResult> ToggleUserStatus(int id, [FromBody] ToggleUserStatusDto dto)
    {
        var user = await _context.Users.FindAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy tài khoản.");

        if (user.Role == "Admin")
            return BadRequest(new { message = "Không thể khóa tài khoản Quản trị viên." });

        user.IsActive = dto.IsActive;
        await _context.SaveChangesAsync();
        return Ok(new { message = dto.IsActive ? "Đã mở khóa tài khoản." : "Đã khóa tài khoản.", user.Id, user.IsActive });
    }

    // UC12: Duyệt / Từ chối yêu cầu trở thành Giảng viên
    [HttpPut("users/{id:int}/instructor-approval")]
    public async Task<IActionResult> ApproveInstructor(int id, [FromQuery] bool approve = true)
    {
        var user = await _context.Users.FindAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy tài khoản.");

        if (approve)
        {
            user.Role = "Instructor";
            user.InstructorRequestStatus = "Approved";
        }
        else
        {
            user.InstructorRequestStatus = "Rejected";
        }

        await _context.SaveChangesAsync();
        return Ok(new { message = approve ? "Đã phê duyệt quyền Giảng viên." : "Đã từ chối yêu cầu Giảng viên.", user.Id, user.Role });
    }

    // UC13: Phê duyệt khóa học
    [HttpPut("courses/{id:int}/approve")]
    public async Task<IActionResult> ApproveCourse(int id)
    {
        var course = await _context.Courses.FindAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy khóa học.");

        course.Status = "Published";
        course.RejectionReason = null;
        course.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Ok(new { message = "Đã phê duyệt và xuất bản khóa học.", course.Id, course.Status });
    }

    // UC13: Từ chối khóa học kèm lý do
    [HttpPut("courses/{id:int}/reject")]
    public async Task<IActionResult> RejectCourse(int id, [FromBody] RejectCourseDto dto)
    {
        var course = await _context.Courses.FindAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy khóa học.");

        course.Status = "Rejected";
        course.RejectionReason = dto.Reason.Trim();
        course.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Ok(new { message = "Đã từ chối khóa học.", course.Id, course.Status, course.RejectionReason });
    }

    // UC14: Xem lịch sử giao dịch VNPay
    [HttpGet("transactions")]
    public async Task<IActionResult> GetTransactions()
    {
        var txs = await _context.PaymentTransactions
            .Include(t => t.Enrollment).ThenInclude(e => e.User)
            .Include(t => t.Enrollment).ThenInclude(e => e.Course)
            .OrderByDescending(t => t.CreatedAt)
            .Take(50)
            .Select(t => new
            {
                t.Id,
                t.TxnRef,
                t.VnpTransactionNo,
                t.Amount,
                t.BankCode,
                t.Status,
                t.CreatedAt,
                t.PaidAt,
                StudentName = t.Enrollment.User.FullName,
                CourseTitle = t.Enrollment.Course.Title
            })
            .ToListAsync();

        return Ok(txs);
    }
}
