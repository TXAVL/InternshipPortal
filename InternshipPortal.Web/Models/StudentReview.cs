using System.ComponentModel.DataAnnotations;

namespace InternshipPortal.Web.Models;

/// <summary>
/// Đánh giá của sinh viên về kỳ thực tập / cổng thực tập. Mỗi đơn thực tập chỉ có 1 đánh giá,
/// và chỉ viết được khi đã hoàn thành kỳ (trúng tuyển + Khoa đã công bố điểm tổng kết).
/// </summary>
public class StudentReview
{
    public int Id { get; set; }

    public int ApplicationId { get; set; }

    [Range(1, 5, ErrorMessage = "Chọn từ 1 đến 5 sao")]
    public int Rating { get; set; }

    [Required(ErrorMessage = "Vui lòng viết cảm nhận")]
    [StringLength(600, MinimumLength = 10, ErrorMessage = "Cảm nhận dài từ 10 đến 600 ký tự")]
    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>Admin có thể ẩn đánh giá không phù hợp khỏi trang chủ.</summary>
    public bool IsVisible { get; set; } = true;

    public Application Application { get; set; } = null!;

    /// <summary>Đơn đã hoàn thành kỳ thực tập: trúng tuyển và Khoa đã công bố điểm tổng kết.</summary>
    public static bool CanReview(Application app) =>
        app.Status == ApplicationStatus.Accepted && app.Evaluation is { IsPublished: true, FinalScore: not null };

    /// <summary>
    /// Điểm trung bình từ số lượt theo mức sao (counts[0] = 1 sao ... counts[4] = 5 sao):
    /// tổng (sao × lượt) / tổng lượt, làm tròn 1 chữ số kiểu thông thường (4,25 → 4,3; 4,375 → 4,4).
    /// </summary>
    public static double Average(int[] counts)
    {
        var total = counts.Sum();
        if (total == 0) return 0;
        var sum = counts.Select((n, i) => n * (i + 1)).Sum();
        // Dùng decimal để 4,25 không bị sai số nhị phân của double (4,2499...) làm tròn xuống 4,2
        return (double)Math.Round((decimal)sum / total, 1, MidpointRounding.AwayFromZero);
    }
}
