using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBSITE_QLVLXD.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace WEBSITE_QLVLXD.Controllers
{
    public class ProjectsController : Controller
    {
        private readonly AppDbContext _context;

        public ProjectsController(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Danh sách dự án công khai (đã được duyệt)
        /// </summary>
        public async Task<IActionResult> Index(string? maDMDA = null)
        {
            try
            {
                var query = _context.DuAns
                    .Include(da => da.DanhMucDuAn)
                    .Include(da => da.User)
                    .Where(da => da.TrangThai == "DaDuyet"); // Chỉ hiển thị dự án đã duyệt

                // Lọc theo danh mục nếu có
                if (!string.IsNullOrEmpty(maDMDA))
                {
                    query = query.Where(da => da.MaDMDA == maDMDA);
                }

                var projects = await query
                    .Select(da => new DuAn
                    {
                        MaDA = da.MaDA,
                        Ma = da.Ma,
                        MaDMDA = da.MaDMDA,
                        TenDA = da.TenDA,
                        DiaDiem = da.DiaDiem,
                        ThongTin = da.ThongTin,
                        TienCoc = da.TienCoc,
                        HinhAnhDA = da.HinhAnhDA,
                        TrangThai = da.TrangThai,
                        NgayTao = da.NgayTao,
                        NgayDuyet = da.NgayDuyet,
                        DanhMucDuAn = da.DanhMucDuAn,
                        User = da.User
                    })
                    .OrderByDescending(da => da.NgayDuyet)
                    .ToListAsync();

                // Lấy danh sách danh mục để hiển thị filter
                var categories = await _context.DanhMucDuAns
                    .OrderBy(dm => dm.TenDMDA)
                    .ToListAsync();

                ViewBag.Categories = categories;
                ViewBag.SelectedCategory = maDMDA;

                return View(projects);
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Có lỗi xảy ra khi tải danh sách dự án: " + ex.Message;
                return View(new List<DuAn>());
            }
        }

        /// <summary>
        /// Trang tạo dự án mới
        /// </summary>
        public async Task<IActionResult> Create(string? returnUrl = null)
        {
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login", "Auth");
            }

            // Lấy danh sách danh mục dự án
            var categories = await _context.DanhMucDuAns
                .OrderBy(dm => dm.TenDMDA)
                .ToListAsync();

            ViewBag.Categories = categories;
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        /// <summary>
        /// Xử lý tạo dự án mới
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Create(DuAn model, IFormFile? hinhAnhFile, string? returnUrl = null)
        {
            try
            {
                if (!IsUserLoggedIn())
                {
                    return Json(new { success = false, message = "Vui lòng đăng nhập!" });
                }

                var userId = HttpContext.Session.GetString("UserId");

                // Tạo mã dự án tự động
                var maDA = await GenerateProjectCode();

                // Xử lý upload hình ảnh
                string? hinhAnhPath = null;
                if (hinhAnhFile != null && hinhAnhFile.Length > 0)
                {
                    hinhAnhPath = await SaveProjectImage(hinhAnhFile, maDA);
                }

                // Tạo dự án mới với trạng thái chờ duyệt
                var duAn = new DuAn
                {
                    MaDA = maDA,
                    Ma = userId!,
                    MaDMDA = model.MaDMDA,
                    TenDA = model.TenDA,
                    DiaDiem = model.DiaDiem,
                    ThongTin = model.ThongTin,
                    TienCoc = 0.0, // Mặc định = 0, sẽ cập nhật khi có đơn hàng
                    HinhAnhDA = hinhAnhPath,
                    TrangThai = "ChoDuyet", // Mặc định chờ duyệt
                    NgayTao = DateTime.Now
                };

                _context.DuAns.Add(duAn);
                await _context.SaveChangesAsync();

                // Xác định URL để redirect
                string redirectUrl;
                if (!string.IsNullOrEmpty(returnUrl))
                {
                    redirectUrl = returnUrl;
                }
                else
                {
                    redirectUrl = Url.Action("Index", "Projects")!;
                }

                return Json(new { 
                    success = true, 
                    message = "Tạo dự án thành công! Dự án đang chờ admin duyệt.",
                    projectId = maDA,
                    redirectUrl = redirectUrl
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        /// <summary>
        /// Trang chỉnh sửa dự án
        /// </summary>
        public async Task<IActionResult> Edit(string id)
        {
            try
            {
                if (string.IsNullOrEmpty(id) || !IsUserLoggedIn())
                {
                    return NotFound();
                }

                var userId = HttpContext.Session.GetString("UserId");
                var project = await _context.DuAns
                    .Include(da => da.DanhMucDuAn)
                    .Where(da => da.MaDA == id && da.Ma == userId)
                    .Select(da => new DuAn
                    {
                        MaDA = da.MaDA,
                        Ma = da.Ma,
                        MaDMDA = da.MaDMDA,
                        TenDA = da.TenDA,
                        DiaDiem = da.DiaDiem,
                        ThongTin = da.ThongTin,
                        TienCoc = da.TienCoc,
                        HinhAnhDA = da.HinhAnhDA,
                        DanhMucDuAn = da.DanhMucDuAn
                    })
                    .FirstOrDefaultAsync();

                if (project == null)
                {
                    return NotFound();
                }

                // Lấy danh sách danh mục dự án
                var categories = await _context.DanhMucDuAns
                    .OrderBy(dm => dm.TenDMDA)
                    .ToListAsync();

                ViewBag.Categories = categories;
                return View(project);
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Có lỗi xảy ra khi tải dự án: " + ex.Message;
                return View("Error");
            }
        }

        /// <summary>
        /// Xử lý cập nhật dự án
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Edit(string id, DuAn model, IFormFile? hinhAnhFile)
        {
            try
            {
                if (!IsUserLoggedIn())
                {
                    return Json(new { success = false, message = "Vui lòng đăng nhập!" });
                }

                var userId = HttpContext.Session.GetString("UserId");
                var existingProject = await _context.DuAns
                    .FirstOrDefaultAsync(da => da.MaDA == id && da.Ma == userId);

                if (existingProject == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy dự án!" });
                }

                // Cập nhật thông tin
                existingProject.MaDMDA = model.MaDMDA;
                existingProject.TenDA = model.TenDA;
                existingProject.DiaDiem = model.DiaDiem;
                existingProject.ThongTin = model.ThongTin;

                // Xử lý upload hình ảnh mới (nếu có)
                if (hinhAnhFile != null && hinhAnhFile.Length > 0)
                {
                    // Xóa hình ảnh cũ (nếu có)
                    if (!string.IsNullOrEmpty(existingProject.HinhAnhDA))
                    {
                        DeleteProjectImage(existingProject.HinhAnhDA);
                    }

                    // Lưu hình ảnh mới
                    existingProject.HinhAnhDA = await SaveProjectImage(hinhAnhFile, id);
                }

                await _context.SaveChangesAsync();

                return Json(new { 
                    success = true, 
                    message = "Cập nhật dự án thành công!"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        /// <summary>
        /// Xóa dự án
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                if (!IsUserLoggedIn())
                {
                    return Json(new { success = false, message = "Vui lòng đăng nhập!" });
                }

                var userId = HttpContext.Session.GetString("UserId");
                var project = await _context.DuAns
                    .Include(da => da.DonHangs)
                    .FirstOrDefaultAsync(da => da.MaDA == id && da.Ma == userId);

                if (project == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy dự án!" });
                }

                // Kiểm tra xem dự án có đơn hàng không
                if (project.DonHangs.Any())
                {
                    return Json(new { success = false, message = "Không thể xóa dự án đã có đơn hàng!" });
                }

                // Xóa hình ảnh (nếu có)
                if (!string.IsNullOrEmpty(project.HinhAnhDA))
                {
                    DeleteProjectImage(project.HinhAnhDA);
                }

                _context.DuAns.Remove(project);
                await _context.SaveChangesAsync();

                return Json(new { 
                    success = true, 
                    message = "Xóa dự án thành công!"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        /// <summary>
        /// Chi tiết dự án
        /// </summary>
        public async Task<IActionResult> Details(string id)
        {
            try
            {
                if (string.IsNullOrEmpty(id))
                {
                    return NotFound();
                }

                var project = await _context.DuAns
                    .Include(da => da.DanhMucDuAn)
                    .Include(da => da.User)
                    .Include(da => da.DonHangs)
                    .Where(da => da.MaDA == id)
                    .Select(da => new DuAn
                    {
                        MaDA = da.MaDA,
                        Ma = da.Ma,
                        MaDMDA = da.MaDMDA,
                        TenDA = da.TenDA,
                        DiaDiem = da.DiaDiem,
                        ThongTin = da.ThongTin,
                        TienCoc = da.TienCoc,
                        HinhAnhDA = da.HinhAnhDA,
                        DanhMucDuAn = da.DanhMucDuAn,
                        User = da.User,
                        DonHangs = da.DonHangs
                    })
                    .FirstOrDefaultAsync();

                if (project == null)
                {
                    return NotFound();
                }

                // Lấy danh sách sản phẩm liên quan từ stored procedure
                var relatedProducts = await GetRelatedProductsByProject(id);
                ViewBag.RelatedProducts = relatedProducts;

                return View(project);
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Có lỗi xảy ra khi tải chi tiết dự án: " + ex.Message;
                return View("Error");
            }
        }

        #region Private Methods

        /// <summary>
        /// Kiểm tra đăng nhập
        /// </summary>
        private bool IsUserLoggedIn()
        {
            return HttpContext.Session.GetString("UserId") != null;
        }

        /// <summary>
        /// Tạo mã dự án tự động
        /// </summary>
        private async Task<string> GenerateProjectCode()
        {
            var lastProject = await _context.DuAns
                .OrderByDescending(da => da.MaDA)
                .FirstOrDefaultAsync();

            if (lastProject == null)
            {
                return "DA001";
            }

            // Lấy số từ mã cuối cùng và tăng lên 1
            var lastNumber = int.Parse(lastProject.MaDA.Substring(2));
            var newNumber = lastNumber + 1;
            return $"DA{newNumber:D3}";
        }

        /// <summary>
        /// Lưu hình ảnh dự án
        /// </summary>
        private async Task<string> SaveProjectImage(IFormFile file, string projectId)
        {
            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "projects");
            
            // Tạo thư mục nếu chưa có
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            // Tạo tên file unique
            var fileExtension = Path.GetExtension(file.FileName);
            var fileName = $"{projectId}_{DateTime.Now:yyyyMMddHHmmss}{fileExtension}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            // Lưu file
            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            // Trả về đường dẫn relative
            return $"\\images\\projects\\{fileName}";
        }

        /// <summary>
        /// Xóa hình ảnh dự án
        /// </summary>
        private void DeleteProjectImage(string imagePath)
        {
            try
            {
                var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", imagePath.TrimStart('\\'));
                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                }
            }
            catch
            {
                // Ignore errors when deleting files
            }
        }

        /// <summary>
        /// Lấy danh sách sản phẩm liên quan từ dự án
        /// </summary>
        private async Task<List<RelatedProduct>> GetRelatedProductsByProject(string projectId)
        {
            var relatedProducts = new List<RelatedProduct>();
            
            try
            {
                using var command = _context.Database.GetDbConnection().CreateCommand();
                command.CommandText = "GetRelatedProductsByProject";
                command.CommandType = CommandType.StoredProcedure;
                
                var parameter = command.CreateParameter();
                parameter.ParameterName = "@MaDA";
                parameter.Value = projectId;
                command.Parameters.Add(parameter);

                await _context.Database.OpenConnectionAsync();
                
                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    relatedProducts.Add(new RelatedProduct
                    {
                        MaSP = reader.GetString("MaSP"),
                        TenSP = reader.GetString("TenSP"),
                        HinhAnh = reader.IsDBNull("HinhAnh") ? null : reader.GetString("HinhAnh"),
                        GiaXuat = reader.IsDBNull("GiaXuat") ? null : reader.GetDouble("GiaXuat"),
                        DonViTinh = reader.IsDBNull("DonViTinh") ? null : reader.GetString("DonViTinh"),
                        SoLuongTon = reader.IsDBNull("SoLuongTon") ? null : reader.GetInt32("SoLuongTon"),
                        MoTa = reader.IsDBNull("MoTaSP") ? null : reader.GetString("MoTaSP"),
                        TenDanhMuc = reader.IsDBNull("TenDanhMuc") ? null : reader.GetString("TenDanhMuc"),
                        TenNuocSanXuat = reader.IsDBNull("TenNuocSanXuat") ? null : reader.GetString("TenNuocSanXuat"),
                        TongSoLuongDat = reader.GetInt32("TongSoLuongDat"),
                        TongGiaTriDat = reader.IsDBNull("TongGiaTriDat") ? null : reader.GetDouble("TongGiaTriDat"),
                        SoLanDat = reader.GetInt32("SoLanDat"),
                        LanDatGanNhat = reader.IsDBNull("LanDatGanNhat") ? null : reader.GetDateTime("LanDatGanNhat")
                    });
                }
            }
            catch (Exception ex)
            {
                // Log error if needed
                Console.WriteLine($"Error getting related products: {ex.Message}");
            }
            finally
            {
                await _context.Database.CloseConnectionAsync();
            }

            return relatedProducts;
        }

        #endregion

        // Các action cũ để tương thích (có thể bỏ nếu không cần)
        public IActionResult VanPhong() => RedirectToAction("Index", new { maDMDA = "DMDA6" });
        public IActionResult TruongHoc() => RedirectToAction("Index", new { maDMDA = "DMDA5" });
        public IActionResult KhachSan() => RedirectToAction("Index", new { maDMDA = "DMDA2" });
        public IActionResult CongTy() => RedirectToAction("Index", new { maDMDA = "DMDA1" });
        public IActionResult NhaO() => RedirectToAction("Index", new { maDMDA = "DMDA3" });
        public IActionResult SuaChuaNho() => RedirectToAction("Index", new { maDMDA = "DMDA4" });
    }
}