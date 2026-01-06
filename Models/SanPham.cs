using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WEBSITE_QLVLXD.Models
{
    public class SanPham
    {
        [Key]
        public required string MaSP { get; set; }

        [Required]
        public required string MaTH { get; set; }

        [Required]
        public required string MaDM { get; set; }

        [Required]
        public required string MaNuocSX { get; set; }

        [MaxLength(100)]
        public string? TenSP { get; set; }

        [MaxLength(2000)]
        public string? MoTaSP { get; set; }

        [MaxLength(20)]
        public string? DonViTinh { get; set; }

        public double? GiaNhap { get; set; }

        public double? GiaXuat { get; set; }

        public DateTime? NgayNhap { get; set; }

        public DateTime? NgayXuat { get; set; }

        public int? SoLuongTon { get; set; }

        public string? HinhAnh { get; set; }

        // Navigation properties
        public virtual DanhMucSanPham? DanhMucSanPham { get; set; }
        public virtual NuocSanXuat? NuocSanXuat { get; set; }
        public virtual ThuongHieu? ThuongHieu { get; set; }
    }
}