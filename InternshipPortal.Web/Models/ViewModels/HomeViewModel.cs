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
    public List<JobPost> ExpiringJobs { get; set; } = new();
    public List<(string Name, int Count)> Majors { get; set; } = new();
    public List<string> Locations { get; set; } = new();
    public List<(int Id, string Name, string? LogoPath, int Jobs)> TopEmployers { get; set; } = new();
}
