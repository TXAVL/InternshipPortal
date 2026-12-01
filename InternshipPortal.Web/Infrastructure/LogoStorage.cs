namespace InternshipPortal.Web.Infrastructure;

/// <summary>
/// Lưu logo doanh nghiệp vào wwwroot/uploads/logos. Chỉ nhận ảnh PNG / JPG / WEBP tối đa 2MB
/// và kiểm tra cả "chữ ký" đầu file, nên đổi đuôi một file khác thành .png cũng bị từ chối.
/// Không nhận SVG vì SVG có thể chứa mã script.
/// </summary>
public static class LogoStorage
{
    public const long MaxBytes = 2 * 1024 * 1024;
    private const string Folder = "uploads/logos";

    /// <summary>Lưu file, trả về đường dẫn web ("/uploads/logos/..."), hoặc thông báo lỗi nếu file không hợp lệ.</summary>
    public static async Task<(string? Path, string? Error)> SaveAsync(IFormFile file, string webRoot)
    {
        if (file.Length == 0) return (null, "File logo trống.");
        if (file.Length > MaxBytes) return (null, "Logo tối đa 2MB.");

        var header = new byte[12];
        await using (var s = file.OpenReadStream())
        {
            _ = await s.ReadAsync(header);
        }
        var ext = DetectExtension(header);
        if (ext == null) return (null, "Logo phải là ảnh PNG, JPG hoặc WEBP.");

        var dir = System.IO.Path.Combine(webRoot, "uploads", "logos");
        Directory.CreateDirectory(dir);
        var name = $"{Guid.NewGuid():N}{ext}";
        await using (var output = new FileStream(System.IO.Path.Combine(dir, name), FileMode.CreateNew))
        {
            await file.CopyToAsync(output);
        }
        return ($"/{Folder}/{name}", null);
    }

    /// <summary>Xóa file logo cũ (chỉ xóa trong thư mục logos, bỏ qua mọi đường dẫn khác).</summary>
    public static void Delete(string? webPath, string webRoot)
    {
        if (string.IsNullOrEmpty(webPath) || !webPath.StartsWith($"/{Folder}/", StringComparison.Ordinal)) return;
        var name = System.IO.Path.GetFileName(webPath);
        var full = System.IO.Path.Combine(webRoot, "uploads", "logos", name);
        try { if (File.Exists(full)) File.Delete(full); } catch (IOException) { }
    }

    private static string? DetectExtension(byte[] h)
    {
        if (h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47) return ".png";
        if (h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return ".jpg";
        if (h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F' && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P') return ".webp";
        return null;
    }
}
