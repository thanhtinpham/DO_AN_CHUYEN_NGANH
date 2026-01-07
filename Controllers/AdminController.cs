using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBSITE_QLVLXD.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace WEBSITE_QLVLXD.Controllers
{
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        // Kiểm tra quyền Admin
        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("UserRole") == "Admin";
        }

        public async Task<IActionResult> Index()
        {
            if (!IsAdmin())
            {
                TempData["ErrorMessage"] = "Bạn không có quyền truy cập trang này.";
                return RedirectToAction("Index", "Home");
            }

            try
            {
                // Lấy thống kê tổng quan
                var stats = new
                {
                    TotalUsers = await _context.Users.CountAsync(),
                    TotalProducts = await _context.SanPhams.CountAsync(),
                    TotalProjects = await _context.DuAns.CountAsync(),
                    TotalOrders = await _context.DonHangs.CountAsync(),
                    AdminUser = HttpContext.Session.GetString("UserName")
                };

                ViewBag.Stats = stats;
                return View();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in Admin Index: {ex.Message}");
                
                // Fallback stats nếu có lỗi database
                var fallbackStats = new
                {
                    TotalUsers = 0,
                    TotalProducts = 0,
                    TotalProjects = 0,
                    TotalOrders = 0,
                    AdminUser = HttpContext.Session.GetString("UserName")
                };

                ViewBag.Stats = fallbackStats;
                ViewBag.ErrorMessage = "Có lỗi khi tải dữ liệu từ database.";
                return View();
            }
        }

        // API endpoints cho các grid views
        public async Task<IActionResult> GetUsers()
        {
            if (!IsAdmin()) 
            {
                return Json(new { success = false, message = "Không có quyền truy cập!" });
            }

            try
            {
                var users = await _context.Users
                    .Select(u => new
                    {
                        u.Ma,
                        u.HoTen,
                        u.Email,
                        u.TenDangNhap,
                        u.Quyen,
                        u.DiaChi,
                        u.SDT,
                        u.TrangThai,
                        TrangThaiHienThi = u.TrangThai == "HoatDong" ? "Hoạt động" : "Không hoạt động",
                        TrangThaiClass = u.TrangThai == "HoatDong" ? "badge bg-success" : "badge bg-danger",
                        IsActive = u.TrangThai == "HoatDong"
                    })
                    .OrderBy(u => u.Quyen)
                    .ThenBy(u => u.HoTen)
                    .ToListAsync();

                return Json(new { success = true, data = users });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetUsers: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra khi tải danh sách người dùng!" });
            }
        }

        /// <summary>
        /// Cập nhật trạng thái người dùng (Hoạt động/Không hoạt động)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> UpdateUserStatus(string maNguoiDung, string trangThai)
        {
            if (!IsAdmin())
            {
                return Json(new { success = false, message = "Không có quyền thực hiện!" });
            }

            try
            {
                // Validate input
                if (string.IsNullOrEmpty(maNguoiDung) || string.IsNullOrEmpty(trangThai))
                {
                    return Json(new { success = false, message = "Thông tin không hợp lệ!" });
                }

                if (trangThai != "HoatDong" && trangThai != "KhongHoatDong")
                {
                    return Json(new { success = false, message = "Trạng thái không hợp lệ!" });
                }

                // Find user
                var user = await _context.Users.FindAsync(maNguoiDung);
                if (user == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy người dùng!" });
                }

                // Prevent admin from deactivating themselves
                var currentUserMa = HttpContext.Session.GetString("UserMa");
                if (user.Ma == currentUserMa && trangThai == "KhongHoatDong")
                {
                    return Json(new { success = false, message = "Không thể vô hiệu hóa tài khoản của chính mình!" });
                }

                // Update status
                var oldStatus = user.TrangThai ?? "HoatDong";
                user.TrangThai = trangThai;
                
                await _context.SaveChangesAsync();

                var statusText = trangThai == "HoatDong" ? "kích hoạt" : "vô hiệu hóa";
                var message = $"Đã {statusText} tài khoản {user.HoTen ?? "N/A"} ({user.Email ?? "N/A"}) thành công!";

                Console.WriteLine($"Admin updated user status: {user.Ma} from {oldStatus} to {trangThai}");

                return Json(new { 
                    success = true, 
                    message = message,
                    data = new {
                        Ma = user.Ma,
                        TrangThai = user.TrangThai,
                        TrangThaiHienThi = trangThai == "HoatDong" ? "Hoạt động" : "Không hoạt động",
                        TrangThaiClass = trangThai == "HoatDong" ? "badge bg-success" : "badge bg-danger"
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in UpdateUserStatus: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra khi cập nhật trạng thái người dùng!" });
            }
        }

        public async Task<IActionResult> GetProjects()
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                var projects = await _context.DuAns
                    .Include(d => d.User)
                    .Include(d => d.DanhMucDuAn)
                    .Select(d => new
                    {
                        d.MaDA,
                        d.TenDA,
                        d.DiaDiem,
                        d.ThongTin,
                        d.TienCoc,
                        UserName = d.User != null ? d.User.HoTen : "N/A",
                        DanhMuc = d.DanhMucDuAn != null ? d.DanhMucDuAn.TenDMDA : "N/A"
                    })
                    .ToListAsync();

                return Json(projects);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetProjects: {ex.Message}");
                return Json(new List<object>());
            }
        }

        public async Task<IActionResult> GetOrders()
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                var orders = await _context.DonHangs
                    .Include(d => d.DuAn)
                    .ThenInclude(da => da.User)
                    .OrderByDescending(d => d.NgayDat)
                    .Select(d => new
                    {
                        d.MaDH,
                        d.NgayDat,
                        d.TongTien,
                        TrangThai = d.TrangThaiDon,
                        d.HinhThucThanhToan,
                        d.TrangThaiThanhToan,
                        ProjectName = d.DuAn != null ? d.DuAn.TenDA : "N/A",
                        UserName = d.DuAn != null && d.DuAn.User != null ? d.DuAn.User.HoTen : "N/A",
                        UserPhone = d.DuAn != null && d.DuAn.User != null && d.DuAn.User.SDT != null ? d.DuAn.User.SDT.ToString() : "N/A",
                        ProjectLocation = d.DuAn != null ? d.DuAn.DiaDiem : "N/A"
                    })
                    .ToListAsync();

                return Json(orders);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetOrders: {ex.Message}");
                return Json(new List<object>());
            }
        }

        /// <summary>
        /// Lấy chi tiết đơn hàng cho admin
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetOrderDetails(string maDH)
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                var order = await _context.DonHangs
                    .Include(d => d.DuAn)
                    .ThenInclude(da => da.User)
                    .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(ct => ct.SanPham)
                    .FirstOrDefaultAsync(d => d.MaDH == maDH);

                if (order == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng!" });
                }

                var orderDetails = new
                {
                    // Thông tin đơn hàng
                    order.MaDH,
                    order.NgayDat,
                    order.TongTien,
                    order.TrangThaiDon,
                    order.TrangThaiThanhToan,
                    order.HinhThucThanhToan,
                    
                    // Thông tin dự án
                    Project = order.DuAn != null ? new
                    {
                        order.DuAn.MaDA,
                        order.DuAn.TenDA,
                        order.DuAn.DiaDiem,
                        order.DuAn.ThongTin
                    } : null,
                    
                    // Thông tin khách hàng
                    Customer = order.DuAn?.User != null ? new
                    {
                        order.DuAn.User.HoTen,
                        order.DuAn.User.Email,
                        order.DuAn.User.SDT,
                        order.DuAn.User.DiaChi
                    } : null,
                    
                    // Chi tiết sản phẩm
                    Items = order.ChiTietDonHangs.Select(ct => new
                    {
                        ct.MaCTDH,
                        ct.MaSP,
                        ProductName = ct.SanPham?.TenSP ?? "N/A",
                        ct.SoLuong,
                        ct.DonGia,
                        ct.ThanhTien,
                        DonViTinh = ct.SanPham?.DonViTinh ?? ""
                    }).ToList()
                };

                return Json(new { success = true, data = orderDetails });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetOrderDetails: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra!" });
            }
        }

        /// <summary>
        /// Duyệt đơn hàng (chuyển từ DangXuLy -> DaDuyet)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ApproveOrder(string maDH)
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                var order = await _context.DonHangs.FirstOrDefaultAsync(d => d.MaDH == maDH);
                if (order == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng!" });
                }

                if (order.TrangThaiDon != "DangXuLy")
                {
                    return Json(new { success = false, message = "Chỉ có thể duyệt đơn hàng đang xử lý!" });
                }

                order.TrangThaiDon = "DaDuyet";
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Duyệt đơn hàng thành công!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in ApproveOrder: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra!" });
            }
        }

        /// <summary>
        /// Từ chối đơn hàng (chuyển từ DangXuLy -> BiTuChoi)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> RejectOrder(string maDH, string lyDo = "")
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                var order = await _context.DonHangs.FirstOrDefaultAsync(d => d.MaDH == maDH);
                if (order == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng!" });
                }

                if (order.TrangThaiDon != "DangXuLy")
                {
                    return Json(new { success = false, message = "Chỉ có thể từ chối đơn hàng đang xử lý!" });
                }

                order.TrangThaiDon = "BiTuChoi";
                // Có thể thêm trường GhiChu để lưu lý do từ chối
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Từ chối đơn hàng thành công!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in RejectOrder: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra!" });
            }
        }

        /// <summary>
        /// Cập nhật trạng thái đơn hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> UpdateOrderStatus(string maDH, string trangThai)
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                var order = await _context.DonHangs.FirstOrDefaultAsync(d => d.MaDH == maDH);
                if (order == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng!" });
                }

                // Validate trạng thái hợp lệ
                var validStatuses = new[] { "ChoCoc", "DangXuLy", "DaDuyet", "DangGiao", "DaGiao", "BiTuChoi", "DaHuy" };
                if (!validStatuses.Contains(trangThai))
                {
                    return Json(new { success = false, message = "Trạng thái không hợp lệ!" });
                }

                order.TrangThaiDon = trangThai;
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Cập nhật trạng thái thành công!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in UpdateOrderStatus: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra!" });
            }
        }

        public async Task<IActionResult> GetProducts()
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                var products = await _context.SanPhams
                    .Include(sp => sp.DanhMucSanPham)
                    .Include(sp => sp.ThuongHieu)
                    .Include(sp => sp.NuocSanXuat)
                    .Select(sp => new
                    {
                        sp.MaSP,
                        sp.TenSP,
                        sp.MaDM,
                        sp.MaTH,
                        sp.MaNuocSX,
                        sp.MoTaSP,
                        sp.DonViTinh,
                        sp.GiaNhap,
                        sp.GiaXuat,
                        sp.NgayNhap,
                        sp.NgayXuat,
                        sp.SoLuongTon,
                        DanhMuc = sp.DanhMucSanPham != null ? sp.DanhMucSanPham.TenDM : "N/A",
                        ThuongHieu = sp.ThuongHieu != null ? sp.ThuongHieu.TenTH : "N/A",
                        NuocSanXuat = sp.NuocSanXuat != null ? sp.NuocSanXuat.TenNuocSX : "N/A",
                        sp.HinhAnh,
                        HasImage = !string.IsNullOrEmpty(sp.HinhAnh)
                    })
                    .ToListAsync();

                return Json(products);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetProducts: {ex.Message}");
                return Json(new List<object>());
            }
        }

        public async Task<IActionResult> GetCategories()
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                var categories = await _context.DanhMucSanPhams
                    .Select(dm => new
                    {
                        dm.MaDM,
                        dm.TenDM
                    })
                    .ToListAsync();

                return Json(categories);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetCategories: {ex.Message}");
                return Json(new List<object>());
            }
        }



        public async Task<IActionResult> GetStatistics()
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                var stats = new
                {
                    UserStats = new
                    {
                        Total = await _context.Users.CountAsync(),
                        Admins = await _context.Users.CountAsync(u => u.Quyen == "Admin"),
                        Customers = await _context.Users.CountAsync(u => u.Quyen == "Customer")
                    },
                    ProjectStats = new
                    {
                        Total = await _context.DuAns.CountAsync(),
                        ByCategory = await _context.DuAns
                            .Include(d => d.DanhMucDuAn)
                            .GroupBy(d => d.DanhMucDuAn != null ? d.DanhMucDuAn.TenDMDA : "Chưa phân loại")
                            .Select(g => new { Category = g.Key, Count = g.Count() })
                            .ToListAsync()
                    },
                    ProductStats = new
                    {
                        Total = await _context.SanPhams.CountAsync(),
                        ByCategory = await _context.SanPhams
                            .GroupBy(sp => sp.MaDM)
                            .Select(g => new { 
                                Category = _context.DanhMucSanPhams
                                    .Where(dm => dm.MaDM == g.Key)
                                    .Select(dm => dm.TenDM)
                                    .FirstOrDefault() ?? "Chưa phân loại", 
                                Count = g.Count() 
                            })
                            .ToListAsync()
                    },
                    OrderStats = new
                    {
                        Total = await _context.DonHangs.CountAsync(),
                        TotalRevenue = await _context.DonHangs.SumAsync(d => d.TongTien ?? 0),
                        ByStatus = await _context.DonHangs
                            .GroupBy(d => d.TrangThaiDon)
                            .Select(g => new { Status = g.Key ?? "Chưa xác định", Count = g.Count() })
                            .ToListAsync()
                    }
                };

                return Json(stats);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetStatistics: {ex.Message}");
                
                // Return fallback stats
                var fallbackStats = new
                {
                    UserStats = new { Total = 0, Admins = 0, Customers = 0 },
                    ProjectStats = new { Total = 0, ByCategory = new List<object>() },
                    ProductStats = new { Total = 0, ByCategory = new List<object>() },
                    OrderStats = new { Total = 0, TotalRevenue = 0.0, ByStatus = new List<object>() }
                };
                
                return Json(fallbackStats);
            }
        }

        // CRUD Operations for Products
        [HttpPost]
        public async Task<IActionResult> CreateProduct([FromForm] SanPham product, IFormFile? imageFile)
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                Console.WriteLine($"CreateProduct called with:");
                Console.WriteLine($"MaSP: '{product.MaSP}'");
                Console.WriteLine($"TenSP: '{product.TenSP}'");
                Console.WriteLine($"MaDM: '{product.MaDM}'");
                Console.WriteLine($"MaTH: '{product.MaTH}'");
                Console.WriteLine($"MaNuocSX: '{product.MaNuocSX}'");
                
                // Validate required fields
                if (string.IsNullOrEmpty(product.MaSP))
                {
                    return Json(new { success = false, message = "Mã sản phẩm không được để trống!" });
                }
                if (string.IsNullOrEmpty(product.MaDM))
                {
                    return Json(new { success = false, message = "Danh mục không được để trống!" });
                }
                if (string.IsNullOrEmpty(product.MaTH))
                {
                    return Json(new { success = false, message = "Thương hiệu không được để trống!" });
                }
                if (string.IsNullOrEmpty(product.MaNuocSX))
                {
                    return Json(new { success = false, message = "Nước sản xuất không được để trống!" });
                }
                
                // Validate field lengths
                if (!string.IsNullOrEmpty(product.MoTaSP) && product.MoTaSP.Length > 2000)
                {
                    return Json(new { success = false, message = "Mô tả sản phẩm không được vượt quá 2000 ký tự!" });
                }
                if (!string.IsNullOrEmpty(product.TenSP) && product.TenSP.Length > 100)
                {
                    return Json(new { success = false, message = "Tên sản phẩm không được vượt quá 100 ký tự!" });
                }
                if (!string.IsNullOrEmpty(product.DonViTinh) && product.DonViTinh.Length > 20)
                {
                    return Json(new { success = false, message = "Đơn vị tính không được vượt quá 20 ký tự!" });
                }
                
                // Kiểm tra mã sản phẩm đã tồn tại
                if (await _context.SanPhams.AnyAsync(sp => sp.MaSP == product.MaSP))
                {
                    return Json(new { success = false, message = "Mã sản phẩm đã tồn tại!" });
                }

                // Xử lý upload ảnh
                if (imageFile != null && imageFile.Length > 0)
                {
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "products");
                    Directory.CreateDirectory(uploadsFolder);

                    var fileName = $"{product.MaSP}_{Path.GetFileName(imageFile.FileName)}";
                    var filePath = Path.Combine(uploadsFolder, fileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await imageFile.CopyToAsync(fileStream);
                    }

                    product.HinhAnh = $"\\images\\products\\{fileName}";
                }

                Console.WriteLine("Adding product to context...");
                _context.SanPhams.Add(product);
                
                Console.WriteLine("Saving changes...");
                await _context.SaveChangesAsync();
                
                Console.WriteLine("Product created successfully!");
                return Json(new { success = true, message = "Thêm sản phẩm thành công!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating product: {ex.Message}");
                Console.WriteLine($"Inner exception: {ex.InnerException?.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                return Json(new { success = false, message = $"Có lỗi xảy ra khi thêm sản phẩm: {ex.Message}" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProduct([FromForm] SanPham product, IFormFile? imageFile)
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                Console.WriteLine($"UpdateProduct called with MaSP: '{product.MaSP}'");
                Console.WriteLine($"TenSP: '{product.TenSP}'");
                Console.WriteLine($"MaDM: '{product.MaDM}'");
                Console.WriteLine($"MaTH: '{product.MaTH}'");
                Console.WriteLine($"MaNuocSX: '{product.MaNuocSX}'");
                
                if (string.IsNullOrEmpty(product.MaSP))
                {
                    Console.WriteLine("ERROR: MaSP is null or empty!");
                    return Json(new { success = false, message = "Mã sản phẩm không được để trống!" });
                }
                
                var existingProduct = await _context.SanPhams.FindAsync(product.MaSP);
                if (existingProduct == null)
                {
                    Console.WriteLine($"ERROR: Product not found with MaSP: '{product.MaSP}'");
                    return Json(new { success = false, message = "Không tìm thấy sản phẩm!" });
                }
                
                Console.WriteLine($"Found existing product: {existingProduct.MaSP} - {existingProduct.TenSP}");

                // Cập nhật thông tin
                existingProduct.TenSP = product.TenSP;
                existingProduct.MaDM = product.MaDM;
                existingProduct.MaTH = product.MaTH;
                existingProduct.MaNuocSX = product.MaNuocSX;
                existingProduct.MoTaSP = product.MoTaSP;
                existingProduct.DonViTinh = product.DonViTinh;
                existingProduct.SoLuongTon = product.SoLuongTon;
                existingProduct.GiaNhap = product.GiaNhap;
                existingProduct.GiaXuat = product.GiaXuat;
                existingProduct.NgayNhap = product.NgayNhap;
                existingProduct.NgayXuat = product.NgayXuat;

                // Xử lý upload ảnh mới
                if (imageFile != null && imageFile.Length > 0)
                {
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "products");
                    Directory.CreateDirectory(uploadsFolder);

                    var fileName = $"{product.MaSP}_{Path.GetFileName(imageFile.FileName)}";
                    var filePath = Path.Combine(uploadsFolder, fileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await imageFile.CopyToAsync(fileStream);
                    }

                    existingProduct.HinhAnh = $"\\images\\products\\{fileName}";
                }

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Cập nhật sản phẩm thành công!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating product: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra khi cập nhật sản phẩm!" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteProduct(string maSP)
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                var product = await _context.SanPhams.FindAsync(maSP);
                if (product == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy sản phẩm!" });
                }

                _context.SanPhams.Remove(product);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Xóa sản phẩm thành công!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting product: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra khi xóa sản phẩm!" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetProduct(string maSP)
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                Console.WriteLine($"Looking for product with MaSP: {maSP}");
                
                var product = await _context.SanPhams.FindAsync(maSP);
                if (product == null)
                {
                    Console.WriteLine($"Product not found with MaSP: {maSP}");
                    
                    // Debug: Check if any products exist
                    var totalProducts = await _context.SanPhams.CountAsync();
                    Console.WriteLine($"Total products in database: {totalProducts}");
                    
                    if (totalProducts > 0)
                    {
                        var allProducts = await _context.SanPhams.Select(p => p.MaSP).ToListAsync();
                        Console.WriteLine($"Available product IDs: {string.Join(", ", allProducts)}");
                    }
                    
                    return Json(new { success = false, message = "Không tìm thấy sản phẩm!" });
                }

                Console.WriteLine($"Found product: {product.MaSP} - {product.TenSP}");
                return Json(new { success = true, data = product });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting product: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                return Json(new { success = false, message = "Có lỗi xảy ra!" });
            }
        }

        // Debug endpoint to check products
        [HttpGet]
        public async Task<IActionResult> DebugProducts()
        {
            try
            {
                Console.WriteLine("DebugProducts called");
                
                // Test basic connection
                var canConnect = await _context.Database.CanConnectAsync();
                Console.WriteLine($"Can connect to database: {canConnect}");
                
                if (!canConnect)
                {
                    return Json(new { success = false, message = "Cannot connect to database" });
                }
                
                // Get all products
                var products = await _context.SanPhams.ToListAsync();
                Console.WriteLine($"Found {products.Count} products");
                
                var result = products.Select(p => new { 
                    p.MaSP, 
                    p.TenSP, 
                    p.MaDM, 
                    p.MaTH, 
                    p.MaNuocSX 
                }).ToList();
                
                foreach (var p in result)
                {
                    Console.WriteLine($"Product: {p.MaSP} - {p.TenSP}");
                }
                
                return Json(new { 
                    success = true, 
                    count = products.Count,
                    products = result
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in DebugProducts: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                return Json(new { success = false, message = ex.Message, stackTrace = ex.StackTrace });
            }
        }

        #region Project Approval Methods

        /// <summary>
        /// Lấy danh sách dự án chờ duyệt
        /// </summary>
        public async Task<IActionResult> GetPendingProjects()
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                var projects = await _context.DuAns
                    .Include(d => d.User)
                    .Include(d => d.DanhMucDuAn)
                    .Where(d => d.TrangThai == "ChoDuyet")
                    .Select(d => new
                    {
                        d.MaDA,
                        d.TenDA,
                        d.DiaDiem,
                        d.ThongTin,
                        d.TrangThai,
                        d.NgayTao,
                        UserName = d.User != null ? d.User.HoTen : "N/A",
                        UserEmail = d.User != null ? d.User.Email : "N/A",
                        DanhMuc = d.DanhMucDuAn != null ? d.DanhMucDuAn.TenDMDA : "N/A",
                        d.HinhAnhDA
                    })
                    .OrderBy(d => d.NgayTao)
                    .ToListAsync();

                return Json(projects);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetPendingProjects: {ex.Message}");
                return Json(new List<object>());
            }
        }

        /// <summary>
        /// Duyệt dự án
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ApproveProject(string maDA)
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                var project = await _context.DuAns.FirstOrDefaultAsync(d => d.MaDA == maDA);
                if (project == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy dự án!" });
                }

                if (project.TrangThai != "ChoDuyet")
                {
                    return Json(new { success = false, message = "Chỉ có thể duyệt dự án đang chờ duyệt!" });
                }

                project.TrangThai = "DaDuyet";
                project.NgayDuyet = DateTime.Now;
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Duyệt dự án thành công!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in ApproveProject: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra!" });
            }
        }

        /// <summary>
        /// Từ chối dự án
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> RejectProject(string maDA, string lyDo = "")
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                var project = await _context.DuAns.FirstOrDefaultAsync(d => d.MaDA == maDA);
                if (project == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy dự án!" });
                }

                if (project.TrangThai != "ChoDuyet")
                {
                    return Json(new { success = false, message = "Chỉ có thể từ chối dự án đang chờ duyệt!" });
                }

                project.TrangThai = "TuChoi";
                project.NgayDuyet = DateTime.Now;
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Từ chối dự án thành công!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in RejectProject: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra!" });
            }
        }

        /// <summary>
        /// Lấy chi tiết dự án cho admin
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetProjectDetails(string maDA)
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                var project = await _context.DuAns
                    .Include(d => d.User)
                    .Include(d => d.DanhMucDuAn)
                    .Include(d => d.DonHangs)
                    .FirstOrDefaultAsync(d => d.MaDA == maDA);

                if (project == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy dự án!" });
                }

                var projectDetails = new
                {
                    // Thông tin dự án
                    project.MaDA,
                    project.TenDA,
                    project.DiaDiem,
                    project.ThongTin,
                    project.TrangThai,
                    project.NgayTao,
                    project.NgayDuyet,
                    project.HinhAnhDA,
                    
                    // Thông tin danh mục
                    DanhMuc = project.DanhMucDuAn != null ? new
                    {
                        project.DanhMucDuAn.MaDMDA,
                        project.DanhMucDuAn.TenDMDA
                    } : null,
                    
                    // Thông tin khách hàng
                    Customer = project.User != null ? new
                    {
                        project.User.Ma,
                        project.User.HoTen,
                        project.User.Email,
                        project.User.SDT,
                        project.User.DiaChi
                    } : null,
                    
                    // Thống kê đơn hàng
                    OrderCount = project.DonHangs?.Count ?? 0,
                    TotalRevenue = project.DonHangs?.Sum(dh => dh.TongTien ?? 0) ?? 0
                };

                return Json(new { success = true, data = projectDetails });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetProjectDetails: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra!" });
            }
        }

        /// <summary>
        /// Cập nhật trạng thái dự án
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> UpdateProjectStatus(string maDA, string trangThai)
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                var project = await _context.DuAns.FirstOrDefaultAsync(d => d.MaDA == maDA);
                if (project == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy dự án!" });
                }

                // Validate trạng thái hợp lệ
                var validStatuses = new[] { "ChoDuyet", "DaDuyet", "TuChoi", "TamDung" };
                if (!validStatuses.Contains(trangThai))
                {
                    return Json(new { success = false, message = "Trạng thái không hợp lệ!" });
                }

                project.TrangThai = trangThai;
                if (trangThai == "DaDuyet" || trangThai == "TuChoi")
                {
                    project.NgayDuyet = DateTime.Now;
                }

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Cập nhật trạng thái thành công!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in UpdateProjectStatus: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra!" });
            }
        }

        #endregion

        #region Revenue Management Methods

        /// <summary>
        /// Trang quản lý doanh thu
        /// </summary>
        public IActionResult Revenue()
        {
            if (!IsAdmin()) 
            {
                TempData["ErrorMessage"] = "Bạn không có quyền truy cập trang này.";
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        /// <summary>
        /// Lấy doanh thu theo đơn hàng
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetRevenueByOrders(DateTime? startDate, DateTime? endDate, string? trangThai)
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                var revenues = new List<RevenueByOrderModel>();
                var connectionString = _context.Database.GetConnectionString();

                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    
                    using (var command = new SqlCommand("sp_GetRevenueByOrders", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        
                        command.Parameters.Add(new SqlParameter("@StartDate", SqlDbType.DateTime) 
                        { 
                            Value = startDate.HasValue ? (object)startDate.Value : DBNull.Value 
                        });
                        command.Parameters.Add(new SqlParameter("@EndDate", SqlDbType.DateTime) 
                        { 
                            Value = endDate.HasValue ? (object)endDate.Value : DBNull.Value 
                        });
                        command.Parameters.Add(new SqlParameter("@TrangThai", SqlDbType.NVarChar, 50) 
                        { 
                            Value = !string.IsNullOrEmpty(trangThai) ? (object)trangThai : DBNull.Value 
                        });

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                revenues.Add(new RevenueByOrderModel
                                {
                                    MaDH = reader.GetString("MaDH"),
                                    NgayDat = reader.GetDateTime("NgayDat"),
                                    TongTien = reader.IsDBNull("TongTien") ? 0.0 : reader.GetDouble("TongTien"),
                                    TrangThaiDon = reader.GetString("TrangThaiDon"),
                                    TrangThaiThanhToan = reader.GetString("TrangThaiThanhToan"),
                                    HinhThucThanhToan = reader.GetString("HinhThucThanhToan"),
                                    TenDA = reader.IsDBNull("TenDA") ? "" : reader.GetString("TenDA"),
                                    DiaDiem = reader.IsDBNull("DiaDiem") ? "" : reader.GetString("DiaDiem"),
                                    NguoiTao = reader.IsDBNull("NguoiTao") ? "" : reader.GetString("NguoiTao"),
                                    EmailNguoiTao = reader.IsDBNull("EmailNguoiTao") ? "" : reader.GetString("EmailNguoiTao"),
                                    LoaiDuAn = reader.IsDBNull("LoaiDuAn") ? "" : reader.GetString("LoaiDuAn")
                                });
                            }
                        }
                    }
                }

                return Json(new { success = true, data = revenues });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetRevenueByOrders: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra khi tải dữ liệu doanh thu theo đơn hàng!" });
            }
        }

        /// <summary>
        /// Lấy doanh thu theo dự án
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetRevenueByProjects(DateTime? startDate, DateTime? endDate)
        {
            if (!IsAdmin()) return Forbid();

            try
            {
                var revenues = new List<RevenueByProjectModel>();
                var connectionString = _context.Database.GetConnectionString();

                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    
                    using (var command = new SqlCommand("sp_GetRevenueByProjects", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        
                        command.Parameters.Add(new SqlParameter("@StartDate", SqlDbType.DateTime) 
                        { 
                            Value = startDate.HasValue ? (object)startDate.Value : DBNull.Value 
                        });
                        command.Parameters.Add(new SqlParameter("@EndDate", SqlDbType.DateTime) 
                        { 
                            Value = endDate.HasValue ? (object)endDate.Value : DBNull.Value 
                        });

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                revenues.Add(new RevenueByProjectModel
                                {
                                    MaDA = reader.GetString("MaDA"),
                                    TenDA = reader.IsDBNull("TenDA") ? "" : reader.GetString("TenDA"),
                                    DiaDiem = reader.IsDBNull("DiaDiem") ? "" : reader.GetString("DiaDiem"),
                                    NgayTao = reader.GetDateTime("NgayTao"),
                                    NguoiTao = reader.IsDBNull("NguoiTao") ? "" : reader.GetString("NguoiTao"),
                                    EmailNguoiTao = reader.IsDBNull("EmailNguoiTao") ? "" : reader.GetString("EmailNguoiTao"),
                                    SDTNguoiTao = reader.IsDBNull("SDTNguoiTao") ? null : reader.GetDecimal("SDTNguoiTao"),
                                    LoaiDuAn = reader.IsDBNull("LoaiDuAn") ? "" : reader.GetString("LoaiDuAn"),
                                    SoDonHang = reader.GetInt32("SoDonHang"),
                                    TongDoanhThu = reader.IsDBNull("TongDoanhThu") ? 0.0 : reader.GetDouble("TongDoanhThu"),
                                    DoanhThuTrungBinh = reader.IsDBNull("DoanhThuTrungBinh") ? 0.0 : reader.GetDouble("DoanhThuTrungBinh"),
                                    DonHangDauTien = reader.IsDBNull("DonHangDauTien") ? null : reader.GetDateTime("DonHangDauTien"),
                                    DonHangCuoiCung = reader.IsDBNull("DonHangCuoiCung") ? null : reader.GetDateTime("DonHangCuoiCung")
                                });
                            }
                        }
                    }
                }

                return Json(new { success = true, data = revenues });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetRevenueByProjects: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra khi tải dữ liệu doanh thu theo dự án!" });
            }
        }

        /// <summary>
        /// Lấy doanh thu theo tháng
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetRevenueByMonth(int? year)
        {
            if (!IsAdmin()) 
            {
                return Json(new { success = false, message = "Không có quyền truy cập!" });
            }

            try
            {
                var revenues = new List<RevenueByMonthModel>();
                var connectionString = _context.Database.GetConnectionString();

                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    
                    using (var command = new SqlCommand("sp_GetRevenueByMonth", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        
                        command.Parameters.Add(new SqlParameter("@Year", SqlDbType.Int) 
                        { 
                            Value = year.HasValue ? (object)year.Value : DBNull.Value 
                        });

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                revenues.Add(new RevenueByMonthModel
                                {
                                    Nam = reader.GetInt32("Nam"),
                                    Thang = reader.GetInt32("Thang"),
                                    TenThang = reader.GetString("TenThang"),
                                    SoDonHang = reader.GetInt32("SoDonHang"),
                                    DoanhThu = reader.IsDBNull("DoanhThu") ? 0.0 : reader.GetDouble("DoanhThu"),
                                    DoanhThuTrungBinh = reader.IsDBNull("DoanhThuTrungBinh") ? 0.0 : reader.GetDouble("DoanhThuTrungBinh")
                                });
                            }
                        }
                    }
                }

                return Json(new { success = true, data = revenues });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetRevenueByMonth: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                return Json(new { success = false, message = "Có lỗi xảy ra khi tải dữ liệu doanh thu theo tháng!", error = ex.Message });
            }
        }

        /// <summary>
        /// Lấy doanh thu theo năm
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetRevenueByYear()
        {
            if (!IsAdmin()) 
            {
                return Json(new { success = false, message = "Không có quyền truy cập!" });
            }

            try
            {
                var revenues = new List<RevenueByYearModel>();
                var connectionString = _context.Database.GetConnectionString();

                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    
                    using (var command = new SqlCommand("sp_GetRevenueByYear", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                revenues.Add(new RevenueByYearModel
                                {
                                    Nam = reader.GetInt32("Nam"),
                                    SoDonHang = reader.GetInt32("SoDonHang"),
                                    DoanhThu = reader.IsDBNull("DoanhThu") ? 0.0 : reader.GetDouble("DoanhThu"),
                                    DoanhThuTrungBinh = reader.IsDBNull("DoanhThuTrungBinh") ? 0.0 : reader.GetDouble("DoanhThuTrungBinh"),
                                    DonHangDauTien = reader.GetDateTime("DonHangDauTien"),
                                    DonHangCuoiCung = reader.GetDateTime("DonHangCuoiCung"),
                                    SoDuAnCoDoanhThu = reader.GetInt32("SoDuAnCoDoanhThu")
                                });
                            }
                        }
                    }
                }

                return Json(new { success = true, data = revenues });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetRevenueByYear: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                return Json(new { success = false, message = "Có lỗi xảy ra khi tải dữ liệu doanh thu theo năm!", error = ex.Message });
            }
        }

        /// <summary>
        /// Lấy tổng quan doanh thu
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetRevenueOverview()
        {
            if (!IsAdmin()) 
            {
                return Json(new { success = false, message = "Không có quyền truy cập!" });
            }

            try
            {
                var overviews = new List<RevenueOverviewModel>();
                var connectionString = _context.Database.GetConnectionString();

                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    
                    using (var command = new SqlCommand("sp_GetRevenueOverview", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            do
                            {
                                while (await reader.ReadAsync())
                                {
                                    var overview = new RevenueOverviewModel
                                    {
                                        LoaiBaoCao = reader.GetString("LoaiBaoCao")
                                    };

                                    // Xử lý các trường khác nhau tùy theo loại báo cáo
                                    if (overview.LoaiBaoCao == "TongQuan")
                                    {
                                        overview.TongSoDonHang = reader.GetInt32("TongSoDonHang");
                                        overview.TongDoanhThu = reader.IsDBNull("TongDoanhThu") ? 0.0 : reader.GetDouble("TongDoanhThu");
                                        overview.DoanhThuTrungBinh = reader.IsDBNull("DoanhThuTrungBinh") ? 0.0 : reader.GetDouble("DoanhThuTrungBinh");
                                        overview.SoDuAnCoDoanhThu = reader.GetInt32("SoDuAnCoDoanhThu");
                                        overview.SoKhachHangCoDoanhThu = reader.GetInt32("SoKhachHangCoDoanhThu");
                                    }
                                    else
                                    {
                                        overview.SoDonHang = reader.GetInt32("SoDonHang");
                                        overview.DoanhThu = reader.IsDBNull("DoanhThu") ? 0.0 : reader.GetDouble("DoanhThu");
                                    }

                                    overviews.Add(overview);
                                }
                            } while (await reader.NextResultAsync());
                        }
                    }
                }

                return Json(new { success = true, data = overviews });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetRevenueOverview: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                return Json(new { success = false, message = "Có lỗi xảy ra khi tải tổng quan doanh thu!", error = ex.Message });
            }
        }

        #endregion

        #region Inventory Management Methods

        /// <summary>
        /// Xác nhận thanh toán cọc và trừ kho
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ConfirmDepositAndDeductInventory(string maDH)
        {
            if (!IsAdmin())
            {
                return Json(new { success = false, message = "Không có quyền thực hiện!" });
            }

            try
            {
                var maDHParam = new SqlParameter("@MaDH", SqlDbType.NVarChar, 50) { Value = maDH };

                var result = await _context.Database
                    .SqlQueryRaw<DepositResult>("EXEC sp_ConfirmDeposit30_WithInventoryDeduction @MaDH", maDHParam)
                    .ToListAsync();

                var depositResult = result.FirstOrDefault();
                if (depositResult?.Status == "SUCCESS")
                {
                    return Json(new
                    {
                        success = true,
                        message = "Xác nhận cọc và trừ kho thành công!",
                        depositAmount = depositResult.TienCoc
                    });
                }

                return Json(new { success = false, message = "Có lỗi xảy ra!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        /// <summary>
        /// Trừ kho thủ công cho đơn hàng đã thanh toán
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ManualDeductInventory(string maDH)
        {
            if (!IsAdmin())
            {
                return Json(new { success = false, message = "Không có quyền thực hiện!" });
            }

            try
            {
                var maDHParam = new SqlParameter("@MaDH", SqlDbType.NVarChar, 50) { Value = maDH };

                var result = await _context.Database
                    .SqlQueryRaw<InventoryResult>("EXEC sp_DeductInventoryAfterPayment @MaDH", maDHParam)
                    .ToListAsync();

                var inventoryResult = result.FirstOrDefault();
                if (inventoryResult?.Status == "SUCCESS")
                {
                    return Json(new
                    {
                        success = true,
                        message = "Trừ kho thành công!",
                        processedItems = inventoryResult.SoSanPhamDaTru
                    });
                }

                return Json(new { 
                    success = false, 
                    message = inventoryResult?.ThongBao ?? "Có lỗi xảy ra!" 
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        /// <summary>
        /// Hủy đơn hàng và hoàn trả kho
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CancelOrderAndRestore(string maDH)
        {
            if (!IsAdmin())
            {
                return Json(new { success = false, message = "Không có quyền thực hiện!" });
            }

            try
            {
                var maDHParam = new SqlParameter("@MaDH", SqlDbType.NVarChar, 50) { Value = maDH };

                var result = await _context.Database
                    .SqlQueryRaw<RestoreResult>("EXEC sp_RestoreInventoryOnCancel @MaDH", maDHParam)
                    .ToListAsync();

                var restoreResult = result.FirstOrDefault();
                if (restoreResult?.Status == "SUCCESS")
                {
                    return Json(new
                    {
                        success = true,
                        message = "Hủy đơn và hoàn trả kho thành công!"
                    });
                }

                return Json(new { success = false, message = "Có lỗi xảy ra!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        #endregion

        #region Category Management Methods

        /// <summary>
        /// Lấy danh sách danh mục với stored procedure
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetCategoriesWithDetails()
        {
            if (!IsAdmin()) 
            {
                return Json(new { success = false, message = "Không có quyền truy cập!" });
            }

            try
            {
                var categories = new List<object>();
                var connectionString = _context.Database.GetConnectionString();

                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    
                    using (var command = new SqlCommand("sp_GetCategories", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                categories.Add(new
                                {
                                    MaDM = reader.GetString("MaDM"),
                                    TenDM = reader.GetString("TenDM"),
                                    SoSanPham = reader.GetInt32("SoSanPham"),
                                    GiaThapNhat = reader.IsDBNull("GiaThapNhat") ? 0.0 : reader.GetDouble("GiaThapNhat"),
                                    GiaCaoNhat = reader.IsDBNull("GiaCaoNhat") ? 0.0 : reader.GetDouble("GiaCaoNhat"),
                                    TongTonKho = reader.IsDBNull("TongTonKho") ? 0 : reader.GetInt32("TongTonKho")
                                });
                            }
                        }
                    }
                }

                return Json(new { success = true, data = categories });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetCategoriesWithDetails: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra khi tải danh sách danh mục!" });
            }
        }

        /// <summary>
        /// Lấy chi tiết danh mục theo ID
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetCategoryDetails(string maDM)
        {
            if (!IsAdmin()) 
            {
                return Json(new { success = false, message = "Không có quyền truy cập!" });
            }

            try
            {
                var connectionString = _context.Database.GetConnectionString();

                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    
                    using (var command = new SqlCommand("sp_GetCategoryById", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.Parameters.Add(new SqlParameter("@MaDM", SqlDbType.NVarChar, 10) { Value = maDM });

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                var category = new
                                {
                                    MaDM = reader.GetString("MaDM"),
                                    TenDM = reader.GetString("TenDM"),
                                    SoSanPham = reader.GetInt32("SoSanPham"),
                                    GiaThapNhat = reader.IsDBNull("GiaThapNhat") ? 0.0 : reader.GetDouble("GiaThapNhat"),
                                    GiaCaoNhat = reader.IsDBNull("GiaCaoNhat") ? 0.0 : reader.GetDouble("GiaCaoNhat"),
                                    TongTonKho = reader.IsDBNull("TongTonKho") ? 0 : reader.GetInt32("TongTonKho")
                                };

                                return Json(new { success = true, data = category });
                            }
                        }
                    }
                }

                return Json(new { success = false, message = "Không tìm thấy danh mục!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetCategoryDetails: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra!" });
            }
        }

        /// <summary>
        /// Thêm danh mục mới
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateCategory(string maDM, string tenDM)
        {
            if (!IsAdmin()) 
            {
                return Json(new { success = false, message = "Không có quyền thực hiện!" });
            }

            try
            {
                if (string.IsNullOrEmpty(maDM) || string.IsNullOrEmpty(tenDM))
                {
                    return Json(new { success = false, message = "Vui lòng nhập đầy đủ thông tin!" });
                }

                var connectionString = _context.Database.GetConnectionString();

                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    
                    using (var command = new SqlCommand("sp_CreateCategory", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.Parameters.Add(new SqlParameter("@MaDM", SqlDbType.NVarChar, 10) { Value = maDM });
                        command.Parameters.Add(new SqlParameter("@TenDM", SqlDbType.NVarChar, 50) { Value = tenDM });

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                var status = reader.GetString("Status");
                                var message = reader.GetString("Message");

                                return Json(new { success = status == "SUCCESS", message = message });
                            }
                        }
                    }
                }

                return Json(new { success = false, message = "Có lỗi xảy ra!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in CreateCategory: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra khi thêm danh mục!" });
            }
        }

        /// <summary>
        /// Cập nhật danh mục
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> UpdateCategory(string maDM, string tenDM)
        {
            if (!IsAdmin()) 
            {
                return Json(new { success = false, message = "Không có quyền thực hiện!" });
            }

            try
            {
                if (string.IsNullOrEmpty(maDM) || string.IsNullOrEmpty(tenDM))
                {
                    return Json(new { success = false, message = "Vui lòng nhập đầy đủ thông tin!" });
                }

                var connectionString = _context.Database.GetConnectionString();

                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    
                    using (var command = new SqlCommand("sp_UpdateCategory", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.Parameters.Add(new SqlParameter("@MaDM", SqlDbType.NVarChar, 10) { Value = maDM });
                        command.Parameters.Add(new SqlParameter("@TenDM", SqlDbType.NVarChar, 50) { Value = tenDM });

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                var status = reader.GetString("Status");
                                var message = reader.GetString("Message");

                                return Json(new { success = status == "SUCCESS", message = message });
                            }
                        }
                    }
                }

                return Json(new { success = false, message = "Có lỗi xảy ra!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in UpdateCategory: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra khi cập nhật danh mục!" });
            }
        }

        /// <summary>
        /// Xóa danh mục
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> DeleteCategory(string maDM)
        {
            if (!IsAdmin()) 
            {
                return Json(new { success = false, message = "Không có quyền thực hiện!" });
            }

            try
            {
                if (string.IsNullOrEmpty(maDM))
                {
                    return Json(new { success = false, message = "Mã danh mục không hợp lệ!" });
                }

                var connectionString = _context.Database.GetConnectionString();

                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    
                    using (var command = new SqlCommand("sp_DeleteCategory", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.Parameters.Add(new SqlParameter("@MaDM", SqlDbType.NVarChar, 10) { Value = maDM });

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                var status = reader.GetString("Status");
                                var message = reader.GetString("Message");

                                return Json(new { success = status == "SUCCESS", message = message });
                            }
                        }
                    }
                }

                return Json(new { success = false, message = "Có lỗi xảy ra!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in DeleteCategory: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra khi xóa danh mục!" });
            }
        }

        #endregion
    }
} 