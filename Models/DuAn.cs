using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WEBSITE_QLVLXD.Models
{
    public class DuAn
    {
        [Key]
        [StringLength(20)]
        public required string MaDA { get; set; }

        [Required]
        [StringLength(10)]
        public required string Ma { get; set; }

        [StringLength(20)]
        public string? MaDMDA { get; set; }

        [StringLength(100)]
        public string? TenDA { get; set; }

        [StringLength(100)]
        public string? DiaDiem { get; set; }

        [StringLength(200)]
        public string? ThongTin { get; set; }

        public double? TienCoc { get; set; }

        [StringLength(100)]
        public string? HinhAnhDA { get; set; }

        [StringLength(50)]
        public string? TrangThai { get; set; } = "ChoDuyet"; // ChoDuyet, DaDuyet, TuChoi

        public DateTime? NgayTao { get; set; } = DateTime.Now;

        public DateTime? NgayDuyet { get; set; }

        // Navigation properties
        public virtual User? User { get; set; }
        public virtual DanhMucDuAn? DanhMucDuAn { get; set; }
        public virtual ICollection<DonHang> DonHangs { get; set; } = new List<DonHang>();
    }
}