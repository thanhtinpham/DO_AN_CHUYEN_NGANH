using System.ComponentModel.DataAnnotations;

namespace WEBSITE_QLVLXD.Models
{
    /// <summary>
    /// Model nhận kết quả từ stored procedure đặt hàng - trường hợp thành công
    /// </summary>
    public class OrderSuccessResult
    {
        public string Status { get; set; } = "";
        public string? MaDonHang { get; set; }
        public decimal? TongTien { get; set; }
        public string? TrangThaiDon { get; set; }
        public string? TrangThaiThanhToan { get; set; }
        public bool? RequireDeposit { get; set; }
        public decimal? DepositAmount { get; set; }
    }

    /// <summary>
    /// Model nhận kết quả từ stored procedure đặt hàng - trường hợp thiếu hàng
    /// </summary>
    public class OrderInsufficientResult
    {
        public string Status { get; set; } = "";
        public string? MaSP { get; set; }
        public string? TenSP { get; set; }
        public int? SoLuongYeuCau { get; set; }
        public int? SoLuongTon { get; set; }
        public int? SoLuongThieu { get; set; }
    }

    /// <summary>
    /// Model nhận kết quả từ stored procedure đặt hàng - tổng hợp
    /// </summary>
    public class OrderResult
    {
        public string Status { get; set; } = "";
        public string? MaDonHang { get; set; }
        public decimal? TongTien { get; set; }
        public string? TrangThaiDon { get; set; }
        public string? TrangThaiThanhToan { get; set; }
        public bool? RequireDeposit { get; set; }
        public decimal? DepositAmount { get; set; }
        
        // Cho trường hợp không đủ tồn kho - tất cả nullable
        public string? MaSP { get; set; }
        public string? TenSP { get; set; }
        public int? SoLuongYeuCau { get; set; }
        public int? SoLuongTon { get; set; }
        public int? SoLuongThieu { get; set; }
    }

    /// <summary>
    /// Model nhận kết quả từ stored procedure xác nhận cọc
    /// </summary>
    public class DepositResult
    {
        public string Status { get; set; } = "";
        public string? MaDonHang { get; set; }
        public decimal TienCoc { get; set; }
        public string? ThongBao { get; set; }
    }

    /// <summary>
    /// Model nhận kết quả từ stored procedure trừ kho
    /// </summary>
    public class InventoryResult
    {
        public string Status { get; set; } = "";
        public string? MaDonHang { get; set; }
        public int SoSanPhamDaTru { get; set; }
        public DateTime ThoiGianTruKho { get; set; }
        public string? ThongBao { get; set; }
    }

    /// <summary>
    /// Model nhận kết quả từ stored procedure hoàn trả kho
    /// </summary>
    public class RestoreResult
    {
        public string Status { get; set; } = "";
        public string? ThongBao { get; set; }
    }

    /// <summary>
    /// Model cho việc kiểm tra tồn kho
    /// </summary>
    public class InventoryCheckItem
    {
        public string MaSP { get; set; } = "";
        public string TenSP { get; set; } = "";
        public int SoLuongYeuCau { get; set; }
        public int SoLuongTon { get; set; }
        public string TrangThai { get; set; } = "";
        public int SoLuongThieu { get; set; }
    }
}