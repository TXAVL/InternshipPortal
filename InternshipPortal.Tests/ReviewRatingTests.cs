using InternshipPortal.Web.Models;

namespace InternshipPortal.Tests;

public class ReviewRatingTests
{
    [Theory]
    // counts: 1★, 2★, 3★, 4★, 5★
    [InlineData(new[] { 0, 0, 1, 3, 4 }, 4.4)]   // 35 / 8 = 4,375 → 4,4 (dữ liệu mẫu)
    [InlineData(new[] { 0, 0, 0, 3, 1 }, 4.3)]   // 17 / 4 = 4,25  → 4,3 (không bị làm tròn xuống)
    [InlineData(new[] { 0, 0, 0, 0, 1 }, 5.0)]
    [InlineData(new[] { 1, 0, 0, 0, 1 }, 3.0)]
    [InlineData(new[] { 0, 1, 1, 0, 0 }, 2.5)]
    [InlineData(new[] { 0, 0, 0, 0, 0 }, 0.0)]   // chưa có đánh giá
    public void Diem_trung_binh_tinh_theo_trong_so_va_lam_tron_1_chu_so(int[] counts, double expected)
    {
        Assert.Equal(expected, StudentReview.Average(counts));
    }
}
