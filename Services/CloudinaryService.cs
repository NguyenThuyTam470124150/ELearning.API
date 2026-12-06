using CloudinaryDotNet;
using CloudinaryDotNet.Actions;

namespace ELearning.API.Services;

public interface IMediaService
{
    Task<string> UploadFileAsync(IFormFile file, string folder, HttpRequest request);
}

public class CloudinaryService : IMediaService
{
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;

    public CloudinaryService(IConfiguration config, IWebHostEnvironment env)
    {
        _config = config;
        _env = env;
    }

    public async Task<string> UploadFileAsync(IFormFile file, string folder, HttpRequest request)
    {
        if (file == null || file.Length == 0)
            throw new ArgumentException("Tệp tin tải lên không hợp lệ.");

        var cloudName = _config["Cloudinary:CloudName"];
        var apiKey = _config["Cloudinary:ApiKey"];
        var apiSecret = _config["Cloudinary:ApiSecret"];

        // Nếu đã cấu hình đầy đủ Cloudinary API Key -> upload lên Cloudinary CDN
        if (!string.IsNullOrWhiteSpace(cloudName) && !string.IsNullOrWhiteSpace(apiKey) && !string.IsNullOrWhiteSpace(apiSecret))
        {
            var account = new Account(cloudName, apiKey, apiSecret);
            var cloudinary = new Cloudinary(account);

            await using var stream = file.OpenReadStream();
            var isVideo = file.ContentType.StartsWith("video/", StringComparison.OrdinalIgnoreCase);

            if (isVideo)
            {
                var uploadParams = new VideoUploadParams
                {
                    File = new FileDescription(file.FileName, stream),
                    Folder = $"elearning/{folder}"
                };
                var result = await cloudinary.UploadAsync(uploadParams);
                if (result.Error != null) throw new InvalidOperationException(result.Error.Message);
                return result.SecureUrl.ToString();
            }
            else
            {
                var uploadParams = new RawUploadParams
                {
                    File = new FileDescription(file.FileName, stream),
                    Folder = $"elearning/{folder}"
                };
                var result = await cloudinary.UploadAsync(uploadParams);
                if (result.Error != null) throw new InvalidOperationException(result.Error.Message);
                return result.SecureUrl.ToString();
            }
        }

        // Chế độ demo local: lưu vào wwwroot/uploads để test ngay không cần khóa Cloudinary
        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var uploadDir = Path.Combine(webRoot, "uploads", folder);
        Directory.CreateDirectory(uploadDir);

        var safeFileName = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName)}";
        var fullPath = Path.Combine(uploadDir, safeFileName);

        await using (var fs = new FileStream(fullPath, FileMode.Create))
        {
            await file.CopyToAsync(fs);
        }

        return $"{request.Scheme}://{request.Host}/uploads/{folder}/{safeFileName}";
    }
}
