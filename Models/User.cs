using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WEBSITE_QLVLXD.Models
{
    [Table("User")]
    public class User
    {
        [Key]
        [StringLength(10)]
        public required string Ma { get; set; }

        [StringLength(50)]
        public string? HoTen { get; set; }

        [StringLength(50)]
        [EmailAddress]
        public string? Email { get; set; }

        [StringLength(100)]
        public string? DiaChi { get; set; }

        [Column(TypeName = "numeric(10,0)")]
        public decimal? SDT { get; set; }

        [StringLength(20)]
        public string? TenDangNhap { get; set; }

        [StringLength(50)]
        public string? MatKhau { get; set; }

        [StringLength(20)]
        public string? Quyen { get; set; }

        [StringLength(20)]
        public string? TrangThai { get; set; } = "HoatDong";

        // Navigation properties
        public virtual ICollection<DuAn> DuAns { get; set; } = new List<DuAn>();

        // Helper properties
        [NotMapped]
        public bool IsActive => TrangThai == "HoatDong";

        [NotMapped]
        public string TrangThaiHienThi => TrangThai switch
        {
            "HoatDong" => "Hoạt động",
            "KhongHoatDong" => "Không hoạt động",
            _ => "Không xác định"
        };

        [NotMapped]
        public string TrangThaiClass => TrangThai switch
        {
            "HoatDong" => "badge bg-success",
            "KhongHoatDong" => "badge bg-danger",
            _ => "badge bg-secondary"
        };
    }
}