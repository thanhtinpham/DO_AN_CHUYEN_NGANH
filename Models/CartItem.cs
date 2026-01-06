namespace WEBSITE_QLVLXD.Models
{
    public class CartItem
    {
        public string MaSP { get; set; } = string.Empty;
        public string TenSP { get; set; } = string.Empty;
        public string HinhAnh { get; set; } = string.Empty;
        public double GiaXuat { get; set; }
        public int SoLuong { get; set; }
        public double ThanhTien => GiaXuat * SoLuong;
        public string DonViTinh { get; set; } = string.Empty;
    }
}