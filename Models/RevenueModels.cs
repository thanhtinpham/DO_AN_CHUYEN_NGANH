using System.ComponentModel.DataAnnotations;

namespace WEBSITE_QLVLXD.Models
{
    /// <summary>
    /// Model cho doanh thu theo đơn hàng
    /// </summary>
    public class RevenueByOrderModel
    {
        public string MaDH { get; set; } = string.Empty;
        public DateTime NgayDat { get; set; }
        public double TongTien { get; set; }
        public string TrangThaiDon { get; set; } = string.Empty;
        public string TrangThaiThanhToan { get; set; } = string.Empty;
        public string HinhThucThanhToan { get; set; } = string.Empty;
        public string TenDA { get; set; } = string.Empty;
        public string DiaDiem { get; set; } = string.Empty;
        public string NguoiTao { get; set; } = string.Empty;
        public string EmailNguoiTao { get; set; } = string.Empty;
        public string LoaiDuAn { get; set; } = string.Empty;
    }

    /// <summary>
    /// Model cho doanh thu theo dự án
    /// </summary>
    public class RevenueByProjectModel
    {
        public string MaDA { get; set; } = string.Empty;
        public string TenDA { get; set; } = string.Empty;
        public string DiaDiem { get; set; } = string.Empty;
        public DateTime NgayTao { get; set; }
        public string NguoiTao { get; set; } = string.Empty;
        public string EmailNguoiTao { get; set; } = string.Empty;
        public decimal? SDTNguoiTao { get; set; }
        public string LoaiDuAn { get; set; } = string.Empty;
        public int SoDonHang { get; set; }
        public double TongDoanhThu { get; set; }
        public double DoanhThuTrungBinh { get; set; }
        public DateTime? DonHangDauTien { get; set; }
        public DateTime? DonHangCuoiCung { get; set; }
    }

    /// <summary>
    /// Model cho doanh thu theo tháng
    /// </summary>
    public class RevenueByMonthModel
    {
        public int Nam { get; set; }
        public int Thang { get; set; }
        public string TenThang { get; set; } = string.Empty;
        public int SoDonHang { get; set; }
        public double DoanhThu { get; set; }
        public double DoanhThuTrungBinh { get; set; }
    }

    /// <summary>
    /// Model cho doanh thu theo năm
    /// </summary>
    public class RevenueByYearModel
    {
        public int Nam { get; set; }
        public int SoDonHang { get; set; }
        public double DoanhThu { get; set; }
        public double DoanhThuTrungBinh { get; set; }
        public DateTime DonHangDauTien { get; set; }
        public DateTime DonHangCuoiCung { get; set; }
        public int SoDuAnCoDoanhThu { get; set; }
    }

    /// <summary>
    /// Model cho tổng quan doanh thu
    /// </summary>
    public class RevenueOverviewModel
    {
        public string LoaiBaoCao { get; set; } = string.Empty;
        public int TongSoDonHang { get; set; }
        public double TongDoanhThu { get; set; }
        public double DoanhThuTrungBinh { get; set; }
        public int SoDuAnCoDoanhThu { get; set; }
        public int SoKhachHangCoDoanhThu { get; set; }
        public int SoDonHang { get; set; }
        public double DoanhThu { get; set; }
    }

    /// <summary>
    /// Model cho filter doanh thu
    /// </summary>
    public class RevenueFilterModel
    {
        [Display(Name = "Từ ngày")]
        [DataType(DataType.Date)]
        public DateTime? StartDate { get; set; }

        [Display(Name = "Đến ngày")]
        [DataType(DataType.Date)]
        public DateTime? EndDate { get; set; }

        [Display(Name = "Trạng thái")]
        public string? TrangThai { get; set; }

        [Display(Name = "Năm")]
        public int? Year { get; set; }

        [Display(Name = "Loại báo cáo")]
        public string ReportType { get; set; } = "orders";
    }
}