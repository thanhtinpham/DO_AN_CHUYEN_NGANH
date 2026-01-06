using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBSITE_QLVLXD.Models;
using Microsoft.Data.SqlClient;

namespace WEBSITE_QLVLXD.ViewComponents
{
    public class ProductMenuViewComponent : ViewComponent
    {
        private readonly AppDbContext _context;

        public ProductMenuViewComponent(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            try
            {
                // Sử dụng raw SQL để tránh lỗi casting
                var danhMucSanPhams = new List<DanhMucSanPham>();
                var connectionString = _context.Database.GetConnectionString();

                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    
                    var sql = "SELECT MaDM, TenDM FROM DanhMucSanPham ORDER BY TenDM";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                danhMucSanPhams.Add(new DanhMucSanPham
                                {
                                    MaDM = reader.GetString(0), // MaDM
                                    TenDM = reader.GetString(1)  // TenDM
                                });
                            }
                        }
                    }
                }
                    
                Console.WriteLine($"=== PRODUCT MENU DEBUG ===");
                Console.WriteLine($"Found {danhMucSanPhams.Count} danh muc san pham");
                foreach (var dm in danhMucSanPhams)
                {
                    Console.WriteLine($"- {dm.MaDM}: {dm.TenDM}");
                }
                Console.WriteLine($"==========================");
                
                return View(danhMucSanPhams);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in ProductMenuViewComponent: {ex.Message}");
                return View(new List<DanhMucSanPham>());
            }
        }
    }
}