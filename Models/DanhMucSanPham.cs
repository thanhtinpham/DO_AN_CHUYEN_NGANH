using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WEBSITE_QLVLXD.Models
{
    public class DanhMucSanPham
    {
        [Key]
        [StringLength(20)]
        public required string MaDM { get; set; }

        [Required]
        [StringLength(255)]
        public required string TenDM { get; set; }

        // Navigation properties
        public virtual ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
    }
}