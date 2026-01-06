using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WEBSITE_QLVLXD.Models
{
    public class ChiTietDonHang
    {
        [Key]
        [StringLength(20)]
        public required string MaCTDH { get; set; }

        [Required]
        [StringLength(20)]
        public required string MaDH { get; set; }

        [Required]
        [StringLength(20)]
        public required string MaSP { get; set; }

        public int? SoLuong { get; set; }

        public double? DonGia { get; set; }

        public double? GiaVon { get; set; }

        public double? ThanhTien { get; set; }

        // Navigation properties
        public virtual DonHang? DonHang { get; set; }
        public virtual SanPham? SanPham { get; set; }
    }
}