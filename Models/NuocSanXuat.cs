using System.ComponentModel.DataAnnotations;

namespace WEBSITE_QLVLXD.Models
{
    public class NuocSanXuat
    {
        [Key]
        public required string MaNuocSX { get; set; }

        public string? TenNuocSX { get; set; }

        // Navigation property
        public virtual ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
    }
}