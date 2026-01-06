using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WEBSITE_QLVLXD.Models
{
    public class DanhMucDuAn
    {
        [Key]
        [StringLength(20)]
        public required string MaDMDA { get; set; }

        [Required]
        [StringLength(255)]
        public required string TenDMDA { get; set; }

        // Navigation properties
        public virtual ICollection<DuAn> DuAns { get; set; } = new List<DuAn>();
    }
}