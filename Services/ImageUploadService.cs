// ImageUploadService — аватар суретін тексеру, сақтау және өшіру.
// IFormFile файлды тек қабылдайды, оның қауіпсіз екенін дәлелдемейді. Сондықтан мұнда сервер өзі тексереді:
//   1) өлшемі 2 МБ-тан аспауы керек;
//   2) кеңейтімі тек .jpg, .jpeg, .png;
//   3) Content-Type тек image/jpeg немесе image/png;
//   4) файлдың алғашқы байттары (magic bytes) шынымен JPEG/PNG екенін көрсетуі керек
//      (мысалы, virus.exe-ні photo.png деп атап жіберсе, осы жерде ұсталады).
// Клиент жіберген файл атауы қолданылмайды: жаңа атау Guid арқылы жасалады.
namespace StudentIdentityApp.Services;

public class ImageUploadService
{
    public const long MaxFileSize = 2 * 1024 * 1024; // 2 МБ
    public static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png" };
    private static readonly string[] AllowedContentTypes = { "image/jpeg", "image/png" };

    // Салыстырмалы жол: wwwroot/uploads/students
    private const string UploadFolder = "uploads/students";

    private readonly IWebHostEnvironment _env;
    private readonly ILogger<ImageUploadService> _logger;

    public ImageUploadService(IWebHostEnvironment env, ILogger<ImageUploadService> logger)
    {
        _env = env;
        _logger = logger;
    }

    // Файлды тексереді. Қате болса — қазақша хабар, бәрі дұрыс болса — null.
    public string? Validate(IFormFile file)
    {
        if (file.Length == 0)
            return "Файл бос.";

        if (file.Length > MaxFileSize)
            return "Файл өлшемі 2 МБ-тан аспауы керек.";

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return "Тек .jpg, .jpeg және .png суреттеріне рұқсат етіледі.";

        if (!AllowedContentTypes.Contains(file.ContentType.ToLowerInvariant()))
            return "Файл түрі JPEG немесе PNG болуы керек.";

        if (!HasImageSignature(file))
            return "Файлдың мазмұны JPEG немесе PNG суретіне сәйкес келмейді.";

        return null;
    }

    // Файлды Guid атауымен сақтап, дерекқорға жазылатын салыстырмалы жолды қайтарады.
    public async Task<string> SaveAsync(IFormFile file)
    {
        var folder = Path.Combine(_env.WebRootPath, "uploads", "students");
        Directory.CreateDirectory(folder); // бума жоқ болса құрады, бар болса ештеңе істемейді

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(folder, fileName);

        await using (var stream = new FileStream(fullPath, FileMode.CreateNew))
        {
            await file.CopyToAsync(stream);
        }

        _logger.LogInformation("Аватар сақталды: {FileName} ({Size} байт)", fileName, file.Length);
        return $"/{UploadFolder}/{fileName}";
    }

    // Ескі аватарды өшіру (Edit кезінде жаңа сурет келсе және Delete кезінде).
    public void Delete(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return;

        // Тек өзіміздің uploads/students бумасындағы файлды ғана өшіреміз.
        var fileName = Path.GetFileName(relativePath);
        var fullPath = Path.Combine(_env.WebRootPath, "uploads", "students", fileName);

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
            _logger.LogInformation("Ескі аватар өшірілді: {FileName}", fileName);
        }
    }

    // JPEG: FF D8 FF, PNG: 89 50 4E 47 0D 0A 1A 0A
    private static bool HasImageSignature(IFormFile file)
    {
        Span<byte> header = stackalloc byte[8];
        using var stream = file.OpenReadStream();
        var read = stream.Read(header);

        var isJpeg = read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        var isPng = read >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                    && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;
        return isJpeg || isPng;
    }
}
