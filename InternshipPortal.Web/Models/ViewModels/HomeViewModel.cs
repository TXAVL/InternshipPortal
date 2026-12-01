namespace InternshipPortal.Web.Models.ViewModels;

/// <summary>Số liệu và danh sách hiển thị trên trang chủ giới thiệu.</summary>
public class HomeViewModel
{
    public int ApprovedCompanies { get; set; }
    public int OpenJobs { get; set; }
    public int Students { get; set; }
    public int AcceptedStudents { get; set; }
    public List<JobPost> LatestJobs { get; set; } = new();
    public List<string> Partners { get; set; } = new();
    public List<StudentReview> Reviews { get; set; } = new();
    /// <summary>Điểm trung bình đã làm tròn 1 chữ số thập phân (kiểu làm tròn thông thường: 4,25 → 4,3).</summary>
    public double AverageRating { get; set; }

    /// <summary>Số đánh giá theo từng mức sao: RatingCounts[0] = 1 sao ... RatingCounts[4] = 5 sao.</summary>
    public int[] RatingCounts { get; set; } = new int[5];

    public int PercentOf(int stars) => ReviewCount == 0 ? 0 : (int)Math.Round(RatingCounts[stars - 1] * 100.0 / ReviewCount, MidpointRounding.AwayFromZero);
    public int ReviewCount { get; set; }
    public List<JobPost> ExpiringJobs { get; set; } = new();
    public List<(string Name, int Count)> Majors { get; set; } = new();
    public List<string> Locations { get; set; } = new();
    public List<(int Id, string Name, string? LogoPath, int Jobs)> TopEmployers { get; set; } = new();
}
