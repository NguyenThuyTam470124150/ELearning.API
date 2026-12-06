using System.Security.Claims;
using ELearning.API.Data;
using ELearning.API.Models.Entities;
using ELearning.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EnrollmentsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IVnPayService _vnPayService;

    public EnrollmentsController(ApplicationDbContext context, IVnPayService vnPayService)
    {
        _context = context;
        _vnPayService = vnPayService;
    }

    private int GetCurrentUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException());

    // Danh sách khóa học học viên đã ghi danh
    [HttpGet("my-courses")]
    [Authorize]
    public async Task<IActionResult> GetMyCourses()
    {
        var userId = GetCurrentUserId();
        var list = await _context.Enrollments
            .Include(e => e.Course).ThenInclude(c => c.Instructor)
            .Include(e => e.Course).ThenInclude(c => c.Category)
            .Where(e => e.UserId == userId && (e.PaymentStatus == "Free" || e.PaymentStatus == "Paid"))
            .OrderByDescending(e => e.EnrolledAt)
            .Select(e => new
            {
                e.Id,
                e.CourseId,
                e.Course.Title,
                e.Course.ThumbnailUrl,
                CategoryName = e.Course.Category.Name,
                InstructorName = e.Course.Instructor.FullName,
                e.ProgressPercent,
                e.PaymentStatus,
                e.PaidAmount,
                e.EnrolledAt
            })
            .ToListAsync();

        return Ok(list);
    }

    // UC04: Ghi danh khóa học (miễn phí -> kích hoạt ngay; trả phí -> tạo giao dịch VNPay Sandbox)
    [HttpPost("enroll/{courseId:int}")]
    [Authorize]
    public async Task<IActionResult> Enroll(int courseId)
    {
        var userId = GetCurrentUserId();
        var course = await _context.Courses.FirstOrDefaultAsync(c => c.Id == courseId && c.Status == "Published")
            ?? throw new KeyNotFoundException("Khóa học không tồn tại hoặc chưa được xuất bản.");

        var existing = await _context.Enrollments
            .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId);

        if (existing != null && (existing.PaymentStatus == "Free" || existing.PaymentStatus == "Paid"))
            return Ok(new { message = "Bạn đã ghi danh khóa học này rồi.", enrolled = true, courseId });

        var effectivePrice = course.DiscountPrice ?? course.Price;

        if (effectivePrice <= 0)
        {
            if (existing == null)
            {
                _context.Enrollments.Add(new Enrollment
                {
                    UserId = userId,
                    CourseId = courseId,
                    PaidAmount = 0,
                    PaymentStatus = "Free",
                    ProgressPercent = 0
                });
            }
            else
            {
                existing.PaymentStatus = "Free";
                existing.PaidAmount = 0;
            }

            await _context.SaveChangesAsync();
            return Ok(new { message = "Ghi danh khóa học miễn phí thành công!", enrolled = true, courseId });
        }

        // Khóa học trả phí -> tạo bản ghi Enrollment Pending + PaymentTransaction + VNPay URL
        if (existing == null)
        {
            existing = new Enrollment
            {
                UserId = userId,
                CourseId = courseId,
                PaidAmount = effectivePrice,
                PaymentStatus = "Pending",
                ProgressPercent = 0
            };
            _context.Enrollments.Add(existing);
            await _context.SaveChangesAsync();
        }

        var txnRef = $"LMS{DateTime.UtcNow:yyyyMMddHHmmss}{Random.Shared.Next(100, 999)}";
        var transaction = new PaymentTransaction
        {
            EnrollmentId = existing.Id,
            TxnRef = txnRef,
            Amount = effectivePrice,
            Status = "Pending"
        };
        _context.PaymentTransactions.Add(transaction);
        await _context.SaveChangesAsync();

        var ipAddr = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
        var paymentUrl = _vnPayService.CreatePaymentUrl(txnRef, effectivePrice, $"Thanh toan khoa hoc {course.Id}", ipAddr);

        return Ok(new
        {
            enrolled = false,
            requiresPayment = true,
            txnRef,
            amount = effectivePrice,
            paymentUrl
        });
    }

    // Xác nhận thanh toán mô phỏng VNPay Sandbox (dùng cho demo bảo vệ offline/local)
    [HttpPost("vnpay-sandbox-confirm/{txnRef}")]
    [Authorize]
    public async Task<IActionResult> ConfirmSandboxPayment(string txnRef)
    {
        var userId = GetCurrentUserId();
        var tx = await _context.PaymentTransactions
            .Include(t => t.Enrollment)
            .FirstOrDefaultAsync(t => t.TxnRef == txnRef && t.Enrollment.UserId == userId)
            ?? throw new KeyNotFoundException("Không tìm thấy giao dịch thanh toán.");

        tx.Status = "Success";
        tx.BankCode = "NCB";
        tx.VnpTransactionNo = $"VNP{Random.Shared.Next(10000000, 99999999)}";
        tx.PaidAt = DateTime.UtcNow;

        tx.Enrollment.PaymentStatus = "Paid";
        tx.Enrollment.PaidAmount = tx.Amount;
        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Thanh toán VNPay Sandbox thành công! Khóa học đã được kích hoạt.",
            courseId = tx.Enrollment.CourseId,
            txnRef = tx.TxnRef,
            vnpTransactionNo = tx.VnpTransactionNo
        });
    }

    // Callback chuẩn từ cổng VNPay Sandbox
    [HttpGet("vnpay-return")]
    public async Task<IActionResult> VnPayReturn()
    {
        var vnpSecureHash = Request.Query["vnp_SecureHash"].ToString();
        var txnRef = Request.Query["vnp_TxnRef"].ToString();
        var responseCode = Request.Query["vnp_ResponseCode"].ToString();

        if (!_vnPayService.ValidateSignature(Request.Query, vnpSecureHash))
            return BadRequest(new { message = "Chữ ký VNPay không hợp lệ." });

        var tx = await _context.PaymentTransactions
            .Include(t => t.Enrollment)
            .FirstOrDefaultAsync(t => t.TxnRef == txnRef);

        if (tx == null)
            return NotFound(new { message = "Không tìm thấy giao dịch." });

        if (responseCode == "00")
        {
            tx.Status = "Success";
            tx.VnpTransactionNo = Request.Query["vnp_TransactionNo"].ToString();
            tx.BankCode = Request.Query["vnp_BankCode"].ToString();
            tx.PaidAt = DateTime.UtcNow;
            tx.Enrollment.PaymentStatus = "Paid";
            await _context.SaveChangesAsync();
            return Ok(new { success = true, message = "Thanh toán thành công.", courseId = tx.Enrollment.CourseId });
        }

        tx.Status = "Failed";
        tx.Enrollment.PaymentStatus = "Failed";
        await _context.SaveChangesAsync();
        return BadRequest(new { success = false, message = "Thanh toán thất bại hoặc bị hủy." });
    }
}
