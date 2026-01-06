using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBSITE_QLVLXD.Models;
using WEBSITE_QLVLXD.Helpers;
using Microsoft.Data.SqlClient;

namespace WEBSITE_QLVLXD.Controllers
{
    public class ProductsController : Controller
    {
        private readonly AppDbContext _context;

        public ProductsController(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Hiển thị danh sách sản phẩm theo danh mục hoặc tất cả sản phẩm
        /// </summary>
        /// <param name="maDM">Mã danh mục sản phẩm (optional)</param>
        public async Task<IActionResult> Index(string? maDM)
        {
            try
            {
                // Lấy danh sách danh mục sản phẩm
                var danhMucSanPhams = await _context.DanhMucSanPhams
                    .OrderBy(dm => dm.TenDM)
                    .ToListAsync();

                // Sử dụng raw SQL với DataReader để xử lý casting an toàn
                var sanPhams = new List<SanPham>();
                var connectionString = _context.Database.GetConnectionString();

                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    
                    var sql = @"
                        SELECT MaSP, MaTH, MaDM, MaNuocSX, TenSP, MoTaSP, DonViTinh, 
                               GiaNhap, GiaXuat, NgayNhap, NgayXuat, SoLuongTon, HinhAnh
                        FROM SanPham";
                    
                    if (!string.IsNullOrEmpty(maDM))
                    {
                        sql += " WHERE MaDM = @maDM";
                    }
                    
                    sql += " ORDER BY TenSP";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        if (!string.IsNullOrEmpty(maDM))
                        {
                            command.Parameters.AddWithValue("@maDM", maDM);
                        }

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                sanPhams.Add(new SanPham
                                {
                                    MaSP = reader.GetString(0), // MaSP
                                    MaTH = reader.GetString(1), // MaTH
                                    MaDM = reader.GetString(2), // MaDM
                                    MaNuocSX = reader.GetString(3), // MaNuocSX
                                    TenSP = reader.IsDBNull(4) ? null : reader.GetString(4), // TenSP
                                    MoTaSP = reader.IsDBNull(5) ? null : reader.GetString(5), // MoTaSP
                                    DonViTinh = reader.IsDBNull(6) ? null : reader.GetString(6), // DonViTinh
                                    GiaNhap = reader.IsDBNull(7) ? null : (double?)reader.GetDouble(7), // GiaNhap - FIXED to double
                                    GiaXuat = reader.IsDBNull(8) ? null : (double?)reader.GetDouble(8), // GiaXuat - FIXED to double
                                    NgayNhap = reader.IsDBNull(9) ? null : reader.GetDateTime(9), // NgayNhap
                                    NgayXuat = reader.IsDBNull(10) ? null : reader.GetDateTime(10), // NgayXuat
                                    SoLuongTon = reader.IsDBNull(11) ? null : reader.GetInt32(11), // SoLuongTon
                                    HinhAnh = reader.IsDBNull(12) ? null : reader.GetString(12) // HinhAnh
                                });
                            }
                        }
                    }
                }

                if (!string.IsNullOrEmpty(maDM))
                {
                    var selectedDanhMuc = danhMucSanPhams.FirstOrDefault(dm => dm.MaDM == maDM);
                    if (selectedDanhMuc != null)
                    {
                        ViewBag.SelectedDanhMuc = selectedDanhMuc;
                        ViewBag.Title = $"Sản phẩm {selectedDanhMuc.TenDM}";
                    }
                }
                else
                {
                    ViewBag.Title = "Tất cả sản phẩm";
                }

                ViewBag.DanhMucSanPhams = danhMucSanPhams;
                ViewBag.SanPhams = sanPhams;

                return View();
            }
            catch (Exception ex)
            {
                // Log lỗi chi tiết
                Console.WriteLine($"Error in Products/Index: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                
                ViewBag.Error = "Có lỗi xảy ra khi tải dữ liệu sản phẩm: " + ex.Message;
                ViewBag.DanhMucSanPhams = new List<DanhMucSanPham>();
                ViewBag.SanPhams = new List<SanPham>();
                ViewBag.Title = "Lỗi tải dữ liệu";
                return View();
            }
        }

        /// <summary>
        /// Trang đặc biệt cho sản phẩm Gạch Ốp Lát với layout riêng
        /// </summary>
        public async Task<IActionResult> GachOpLat()
        {
            try
            {
                // Sử dụng raw SQL với DataReader để xử lý casting an toàn
                var sanPhams = new List<SanPham>();
                var connectionString = _context.Database.GetConnectionString();

                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    
                    var sql = @"
                        SELECT MaSP, MaTH, MaDM, MaNuocSX, TenSP, MoTaSP, DonViTinh, 
                               GiaNhap, GiaXuat, NgayNhap, NgayXuat, SoLuongTon, HinhAnh
                        FROM SanPham
                        WHERE MaDM = @maDM
                        ORDER BY TenSP";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@maDM", "DM1");

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                sanPhams.Add(new SanPham
                                {
                                    MaSP = reader.GetString(0), // MaSP
                                    MaTH = reader.GetString(1), // MaTH
                                    MaDM = reader.GetString(2), // MaDM
                                    MaNuocSX = reader.GetString(3), // MaNuocSX
                                    TenSP = reader.IsDBNull(4) ? null : reader.GetString(4), // TenSP
                                    MoTaSP = reader.IsDBNull(5) ? null : reader.GetString(5), // MoTaSP
                                    DonViTinh = reader.IsDBNull(6) ? null : reader.GetString(6), // DonViTinh
                                    GiaNhap = reader.IsDBNull(7) ? null : (double?)reader.GetDouble(7), // GiaNhap - FIXED to double
                                    GiaXuat = reader.IsDBNull(8) ? null : (double?)reader.GetDouble(8), // GiaXuat - FIXED to double
                                    NgayNhap = reader.IsDBNull(9) ? null : reader.GetDateTime(9), // NgayNhap
                                    NgayXuat = reader.IsDBNull(10) ? null : reader.GetDateTime(10), // NgayXuat
                                    SoLuongTon = reader.IsDBNull(11) ? null : reader.GetInt32(11), // SoLuongTon
                                    HinhAnh = reader.IsDBNull(12) ? null : reader.GetString(12) // HinhAnh
                                });
                            }
                        }
                    }
                }

                ViewBag.Title = "Gạch Ốp Lát";
                return View(sanPhams);
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Có lỗi xảy ra khi tải dữ liệu gạch ốp lát: " + ex.Message;
                ViewBag.Title = "Gạch Ốp Lát";
                return View(new List<SanPham>());
            }
        }

        /// <summary>
        /// Hiển thị chi tiết sản phẩm
        /// </summary>
        /// <param name="maSP">Mã sản phẩm</param>
        public async Task<IActionResult> Details(string maSP)
        {
            if (string.IsNullOrEmpty(maSP))
            {
                return NotFound();
            }

            try
            {
                // Sử dụng raw SQL với DataReader để xử lý casting an toàn
                SanPham? sanPham = null;
                var connectionString = _context.Database.GetConnectionString();

                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    
                    var sql = @"
                        SELECT sp.MaSP, sp.MaTH, sp.MaDM, sp.MaNuocSX, sp.TenSP, sp.MoTaSP, sp.DonViTinh, 
                               sp.GiaNhap, sp.GiaXuat, sp.NgayNhap, sp.NgayXuat, sp.SoLuongTon, sp.HinhAnh,
                               dm.TenDM, th.TenTH, nsx.TenNuocSX
                        FROM SanPham sp
                        LEFT JOIN DanhMucSanPham dm ON sp.MaDM = dm.MaDM
                        LEFT JOIN ThuongHieu th ON sp.MaTH = th.MaTH
                        LEFT JOIN NuocSanXuat nsx ON sp.MaNuocSX = nsx.MaNuocSX
                        WHERE sp.MaSP = @maSP";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@maSP", maSP);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                sanPham = new SanPham
                                {
                                    MaSP = reader.GetString(0), // MaSP
                                    MaTH = reader.GetString(1), // MaTH
                                    MaDM = reader.GetString(2), // MaDM
                                    MaNuocSX = reader.GetString(3), // MaNuocSX
                                    TenSP = reader.IsDBNull(4) ? null : reader.GetString(4), // TenSP
                                    MoTaSP = reader.IsDBNull(5) ? null : reader.GetString(5), // MoTaSP
                                    DonViTinh = reader.IsDBNull(6) ? null : reader.GetString(6), // DonViTinh
                                    GiaNhap = reader.IsDBNull(7) ? null : (double?)reader.GetDouble(7), // GiaNhap - FIXED to double
                                    GiaXuat = reader.IsDBNull(8) ? null : (double?)reader.GetDouble(8), // GiaXuat - FIXED to double
                                    NgayNhap = reader.IsDBNull(9) ? null : reader.GetDateTime(9), // NgayNhap
                                    NgayXuat = reader.IsDBNull(10) ? null : reader.GetDateTime(10), // NgayXuat
                                    SoLuongTon = reader.IsDBNull(11) ? null : reader.GetInt32(11), // SoLuongTon
                                    HinhAnh = reader.IsDBNull(12) ? null : reader.GetString(12), // HinhAnh
                                    
                                    // Navigation properties
                                    DanhMucSanPham = reader.IsDBNull(13) ? null : new DanhMucSanPham { MaDM = reader.GetString(2), TenDM = reader.GetString(13) },
                                    ThuongHieu = reader.IsDBNull(14) ? null : new ThuongHieu { MaTH = reader.GetString(1), TenTH = reader.GetString(14) },
                                    NuocSanXuat = reader.IsDBNull(15) ? null : new NuocSanXuat { MaNuocSX = reader.GetString(3), TenNuocSX = reader.GetString(15) }
                                };
                            }
                        }
                    }
                }

                if (sanPham == null)
                {
                    return NotFound();
                }

                return View(sanPham);
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Có lỗi xảy ra khi tải chi tiết sản phẩm: " + ex.Message;
                return View("Error");
            }
        }

        // Redirect actions cho các danh mục sản phẩm (URL thân thiện)
        public IActionResult SanVinyl() => RedirectToAction("Index", new { maDM = "DM2" });
        public IActionResult VatLieuMatDung() => RedirectToAction("Index", new { maDM = "DM3" });
        public IActionResult VatLieuOpTran() => RedirectToAction("Index", new { maDM = "DM4" });
        public IActionResult VatLieuOpTuong() => RedirectToAction("Index", new { maDM = "DM5" });
        public IActionResult Sat() => RedirectToAction("Index", new { maDM = "DM6" });
        public IActionResult ThietBiVeSinh() => RedirectToAction("Index", new { maDM = "DM9" });

        // Test action để kiểm tra database
        public async Task<IActionResult> TestDb()
        {
            try
            {
                var canConnect = await _context.Database.CanConnectAsync();
                var productCount = await _context.SanPhams.CountAsync();
                var categoryCount = await _context.DanhMucSanPhams.CountAsync();
                
                // Test query đơn giản
                var firstProduct = await _context.SanPhams
                    .Select(sp => new { sp.MaSP, sp.TenSP })
                    .FirstOrDefaultAsync();
                
                // Lấy danh sách danh mục
                var categories = await _context.DanhMucSanPhams
                    .OrderBy(dm => dm.MaDM)
                    .Select(dm => new { dm.MaDM, dm.TenDM })
                    .ToListAsync();
                
                return Json(new { 
                    canConnect = canConnect,
                    productCount = productCount,
                    categoryCount = categoryCount,
                    firstProduct = firstProduct,
                    categories = categories,
                    message = "Database test successful"
                });
            }
            catch (Exception ex)
            {
                return Json(new { 
                    error = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }
    }
}