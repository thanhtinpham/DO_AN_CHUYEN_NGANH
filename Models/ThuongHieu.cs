using System.ComponentModel.DataAnnotations;

namespace WEBSITE_QLVLXD.Models
{
    public class ThuongHieu
    {
        [Key]
        public required string MaTH { get; set; }

        public string? TenTH { get; set; }

        // Navigation property
        public virtual ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
    }
}