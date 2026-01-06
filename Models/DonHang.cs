using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WEBSITE_QLVLXD.Models
{
    public class DonHang
    {
        [Key]
        [StringLength(20)]
        public required string MaDH { get; set; }

        [Required]
        [StringLength(20)]
        public required string MaDA { get; set; }

        public DateTime? NgayDat { get; set; }

        [StringLength(50)]
        public string? TrangThaiDon { get; set; }

        [StringLength(50)]
        public string? HinhThucThanhToan { get; set; }

        public double? TongTien { get; set; }

        [StringLength(50)]
        public string? TrangThaiThanhToan { get; set; }

        // Navigation properties
        public virtual DuAn? DuAn { get; set; }
        public virtual ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();
    }
}