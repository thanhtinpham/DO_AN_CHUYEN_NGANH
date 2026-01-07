using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBSITE_QLVLXD.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace WEBSITE_QLVLXD.Controllers
{
    public class BrandController : Controller
    {
        private readonly AppDbContext _context;

        public BrandController(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Trang hiển thị sản phẩm theo thương hiệu
        /// </summary>
        public async Task<IActionResult> Index(string maTH)
        {
            if (string.IsNullOrEmpty(maTH))
            {
                TempData["ErrorMessage"] = "Không tìm thấy mã thương hiệu!";
                return RedirectToAction("Index", "Products");
            }

            try
            {
                // Lấy thông tin thương hiệu
                var brand = await _context.ThuongHieus.FirstOrDefaultAsync(th => th.MaTH == maTH);
                if (brand == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy thương hiệu!";
                    return RedirectToAction("Index", "Products");
                }

                ViewBag.BrandName = brand.TenTH;
                ViewBag.BrandCode = brand.MaTH;

                // Lấy sản phẩm theo thương hiệu bằng stored procedure
                var products = await GetProductsByBrandAsync(maTH);
                
                // Debug: Log số lượng sản phẩm
                Console.WriteLine($"Brand {maTH} has {products.Count} products");
                foreach (var product in products.Take(3)) // Log 3 sản phẩm đầu
                {
                    Console.WriteLine($"Product: {product.MaSP} - {product.TenSP}");
                }
                
                return View(products);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in Brand Index: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi tải sản phẩm!";
                return RedirectToAction("Index", "Products");
            }
        }

        /// <summary>
        /// API lấy danh sách thương hiệu cho menu
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetBrandsForMenu()
        {
            try
            {
                var brands = new List<object>();
                var connectionString = _context.Database.GetConnectionString();

                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    
                    using (var command = new SqlCommand("sp_GetBrandsForMenu", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                brands.Add(new
                                {
                                    MaTH = reader.GetString("MaTH"),
                                    TenTH = reader.GetString("TenTH"),
                                    SoSanPham = reader.GetInt32("SoSanPham")
                                });
                            }
                        }
                    }
                }

                return Json(new { success = true, data = brands });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetBrandsForMenu: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra!" });
            }
        }

        /// <summary>
        /// Lấy sản phẩm theo thương hiệu bằng stored procedure
        /// </summary>
        private async Task<List<SanPham>> GetProductsByBrandAsync(string maTH)
        {
            var products = new List<SanPham>();
            var connectionString = _context.Database.GetConnectionString();

            Console.WriteLine($"Getting products for brand: {maTH}");

            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();
                
                using (var command = new SqlCommand("sp_GetProductsByBrand", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.Add(new SqlParameter("@MaTH", SqlDbType.NVarChar, 10) { Value = maTH });

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var product = new SanPham
                            {
                                MaSP = reader.GetString("MaSP"),
                                TenSP = reader.GetString("TenSP"),
                                MaDM = reader.GetString("MaDM"),
                                MaTH = reader.GetString("MaTH"),
                                MaNuocSX = reader.GetString("MaNuocSX"),
                                MoTaSP = reader.IsDBNull("MoTaSP") ? null : reader.GetString("MoTaSP"),
                                DonViTinh = reader.IsDBNull("DonViTinh") ? null : reader.GetString("DonViTinh"),
                                GiaXuat = reader.IsDBNull("GiaXuat") ? null : reader.GetDouble("GiaXuat"),
                                SoLuongTon = reader.IsDBNull("SoLuongTon") ? null : reader.GetInt32("SoLuongTon"),
                                HinhAnh = reader.IsDBNull("HinhAnh") ? null : reader.GetString("HinhAnh")
                            };

                            // Thêm thông tin bổ sung
                            product.DanhMucSanPham = new DanhMucSanPham 
                            { 
                                MaDM = reader.GetString("MaDM"),
                                TenDM = reader.IsDBNull("TenDanhMuc") ? "N/A" : reader.GetString("TenDanhMuc") 
                            };
                            
                            product.ThuongHieu = new ThuongHieu 
                            { 
                                MaTH = reader.GetString("MaTH"),
                                TenTH = reader.IsDBNull("TenThuongHieu") ? "N/A" : reader.GetString("TenThuongHieu") 
                            };
                            
                            product.NuocSanXuat = new NuocSanXuat 
                            { 
                                MaNuocSX = reader.GetString("MaNuocSX"),
                                TenNuocSX = reader.IsDBNull("TenNuocSanXuat") ? "N/A" : reader.GetString("TenNuocSanXuat") 
                            };

                            products.Add(product);
                            Console.WriteLine($"Added product: {product.MaSP} - {product.TenSP}");
                        }
                    }
                }
            }

            Console.WriteLine($"Total products found: {products.Count}");
            return products;
        }
    }
}