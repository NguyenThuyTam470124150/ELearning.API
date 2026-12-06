using System.ComponentModel.DataAnnotations;

namespace ELearning.API.Models.DTOs;

// ---- AUTH DTOs ----
public record RegisterDto(
    [Required, MaxLength(100)] string FullName,
    [Required, EmailAddress, MaxLength(150)] string Email,
    [Required, MinLength(6)] string Password
);

public record LoginDto(
    [Required, EmailAddress] string Email,
    [Required] string Password
);

public record RefreshTokenRequestDto(
    [Required] string RefreshToken
);

public record AuthResponseDto(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt,
    UserProfileDto User
);

public record UserProfileDto(
    int Id,
    string FullName,
    string Email,
    string Role,
    string AvatarUrl,
    string Bio,
    string InstructorRequestStatus,
    bool IsActive
);

public record UpdateProfileDto(
    [Required, MaxLength(100)] string FullName,
    [MaxLength(500)] string? AvatarUrl,
    [MaxLength(500)] string? Bio
);

public record ChangePasswordDto(
    [Required] string CurrentPassword,
    [Required, MinLength(6)] string NewPassword
);

// ---- PAGINATION ----
public record PagedResultDto<T>(
    IEnumerable<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages
);

// ---- CATEGORY DTOs ----
public record CreateCategoryDto(
    [Required, MaxLength(100)] string Name,
    [MaxLength(500)] string Description
);

// ---- COURSE & CURRICULUM DTOs ----
public record CreateCourseDto(
    [Required, MaxLength(200)] string Title,
    [Required] string Description,
    [MaxLength(500)] string? ThumbnailUrl,
    [Range(0, 100000000)] decimal Price,
    [Range(0, 100000000)] decimal? DiscountPrice,
    [Required] int CategoryId
);

public record UpdateCourseDto(
    [Required, MaxLength(200)] string Title,
    [Required] string Description,
    [MaxLength(500)] string? ThumbnailUrl,
    [Range(0, 100000000)] decimal Price,
    [Range(0, 100000000)] decimal? DiscountPrice,
    [Required] int CategoryId
);

public record CreateSectionDto(
    [Required, MaxLength(200)] string Title,
    int OrderIndex
);

public record CreateLessonDto(
    [Required, MaxLength(200)] string Title,
    [Required, MaxLength(500)] string VideoUrl,
    [MaxLength(500)] string? DocumentUrl,
    [MaxLength(200)] string? DocumentName,
    int DurationSeconds,
    bool IsPreview,
    int OrderIndex
);

// ---- QUIZ DTOs ----
public record CreateQuizDto(
    [Required, MaxLength(200)] string Title,
    [Range(1, 180)] int DurationMinutes,
    [Range(1, 10)] double PassScore
);

public record CreateQuestionDto(
    [Required] string Content,
    [Required, MaxLength(500)] string OptionA,
    [Required, MaxLength(500)] string OptionB,
    [Required, MaxLength(500)] string OptionC,
    [Required, MaxLength(500)] string OptionD,
    [Required, RegularExpression("^[ABCD]$")] string CorrectOption
);

public record QuizAnswerItemDto(
    int QuestionId,
    string SelectedOption
);

public record SubmitQuizDto(
    [Required] List<QuizAnswerItemDto> Answers
);

public record QuizResultDto(
    int AttemptId,
    int QuizId,
    double Score,
    int CorrectCount,
    int TotalQuestions,
    bool IsPassed,
    double PassScore,
    DateTime SubmittedAt
);

// ---- REVIEW & Q&A DTOs ----
public record CreateReviewDto(
    [Range(1, 5)] int Rating,
    [MaxLength(1000)] string Comment
);

public record CreateCommentDto(
    [Required, MaxLength(1500)] string Content,
    int? ParentCommentId
);

// ---- ADMIN DTOs ----
public record RejectCourseDto(
    [Required, MaxLength(500)] string Reason
);

public record ToggleUserStatusDto(
    bool IsActive
);
