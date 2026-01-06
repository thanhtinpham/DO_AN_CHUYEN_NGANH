namespace WEBSITE_QLVLXD.Models
{
    public class Cart
    {
        public List<CartItem> Items { get; set; } = new List<CartItem>();
        
        public int TotalItems => Items.Sum(item => item.SoLuong);
        
        public double TotalAmount => Items.Sum(item => item.ThanhTien);
        
        public void AddItem(CartItem item)
        {
            var existingItem = Items.FirstOrDefault(i => i.MaSP == item.MaSP);
            if (existingItem != null)
            {
                existingItem.SoLuong += item.SoLuong;
            }
            else
            {
                Items.Add(item);
            }
        }
        
        public void RemoveItem(string maSP)
        {
            Items.RemoveAll(i => i.MaSP == maSP);
        }
        
        public void UpdateQuantity(string maSP, int soLuong)
        {
            var item = Items.FirstOrDefault(i => i.MaSP == maSP);
            if (item != null)
            {
                if (soLuong <= 0)
                {
                    RemoveItem(maSP);
                }
                else
                {
                    item.SoLuong = soLuong;
                }
            }
        }
        
        public void Clear()
        {
            Items.Clear();
        }
    }
}