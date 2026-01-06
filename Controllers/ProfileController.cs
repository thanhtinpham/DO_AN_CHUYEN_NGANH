using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using WEBSITE_QLVLXD.Models;

namespace WEBSITE_QLVLXD.Controllers
{
    public class ProfileController : Controller
    {
        private readonly AppDbContext _context;

        public ProfileController(AppDbContext context)
        {
            _context = context;
        }

        // Kiểm tra đã đăng nhập chưa
        private bool IsLoggedIn()
        {
            return !string.IsNullOrEmpty(HttpContext.Session.GetString("UserId"));
        }

        // Lấy thông tin user hiện tại
        private async Task<User?> GetCurrentUserAsync()
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId)) return null;

            return await _context.Users.FirstOrDefaultAsync(u => u.Ma == userId);
        }

        public async Task<IActionResult> Index()
        {
            if (!IsLoggedIn())
            {
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để xem hồ sơ cá nhân.";
                return RedirectToAction("Login", "Auth");
            }

            try
            {
                var user = await GetCurrentUserAsync();
                if (user == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy thông tin người dùng.";
                    return RedirectToAction("Index", "Home");
                }

                // Lấy thống kê của user
                var userStats = new
                {
                    TotalProjects = await _context.DuAns.CountAsync(d => d.Ma == user.Ma),
                    TotalOrders = await _context.DonHangs
                        .Include(dh => dh.DuAn)
                        .CountAsync(dh => dh.DuAn != null && dh.DuAn.Ma == user.Ma),
                    TotalSpent = await _context.DonHangs
                        .Include(dh => dh.DuAn)
                        .Where(dh => dh.DuAn != null && dh.DuAn.Ma == user.Ma)
                        .SumAsync(dh => dh.TongTien ?? 0)
                };

                ViewBag.UserStats = userStats;
                return View(user);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in Profile Index: {ex.Message}");
                TempData["ErrorMessage"] = "Có lỗi khi tải thông tin hồ sơ.";
                return RedirectToAction("Index", "Home");
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProfile(User model)
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Auth");
            }

            try
            {
                var currentUser = await GetCurrentUserAsync();
                if (currentUser == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy thông tin người dùng.";
                    return RedirectToAction("Index");
                }

                // Cập nhật thông tin (không cho phép thay đổi Ma, Email, TenDangNhap, MatKhau, Quyen)
                currentUser.HoTen = model.HoTen;
                currentUser.DiaChi = model.DiaChi;
                currentUser.SDT = model.SDT;

                _context.Users.Update(currentUser);
                await _context.SaveChangesAsync();

                // Cập nhật session
                HttpContext.Session.SetString("UserName", currentUser.HoTen ?? "");

                TempData["SuccessMessage"] = "Cập nhật hồ sơ thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating profile: {ex.Message}");
                TempData["ErrorMessage"] = "Có lỗi khi cập nhật hồ sơ. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }
        }

        public IActionResult ChangePassword()
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Auth");
            }

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Auth");
            }

            if (string.IsNullOrEmpty(currentPassword) || string.IsNullOrEmpty(newPassword) || string.IsNullOrEmpty(confirmPassword))
            {
                TempData["ErrorMessage"] = "Vui lòng điền đầy đủ thông tin.";
                return View();
            }

            if (newPassword != confirmPassword)
            {
                TempData["ErrorMessage"] = "Mật khẩu mới và xác nhận mật khẩu không khớp.";
                return View();
            }

            if (newPassword.Length < 6)
            {
                TempData["ErrorMessage"] = "Mật khẩu mới phải có ít nhất 6 ký tự.";
                return View();
            }

            try
            {
                var currentUser = await GetCurrentUserAsync();
                if (currentUser == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy thông tin người dùng.";
                    return View();
                }

                // Kiểm tra mật khẩu hiện tại
                if (!VerifyPassword(currentPassword, currentUser.MatKhau ?? ""))
                {
                    TempData["ErrorMessage"] = "Mật khẩu hiện tại không đúng.";
                    return View();
                }

                // Cập nhật mật khẩu mới
                currentUser.MatKhau = HashPassword(newPassword);
                _context.Users.Update(currentUser);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Đổi mật khẩu thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error changing password: {ex.Message}");
                TempData["ErrorMessage"] = "Có lỗi khi đổi mật khẩu. Vui lòng thử lại.";
                return View();
            }
        }

        // API để lấy dự án của user
        public async Task<IActionResult> GetMyProjects()
        {
            if (!IsLoggedIn()) return Forbid();

            try
            {
                var userId = HttpContext.Session.GetString("UserId");
                var projects = await _context.DuAns
                    .Include(d => d.DanhMucDuAn)
                    .Where(d => d.Ma == userId)
                    .Select(d => new
                    {
                        d.MaDA,
                        d.TenDA,
                        d.DiaDiem,
                        d.ThongTin,
                        d.TienCoc,
                        DanhMuc = d.DanhMucDuAn != null ? d.DanhMucDuAn.TenDMDA : "Chưa phân loại"
                    })
                    .ToListAsync();

                return Json(projects);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting user projects: {ex.Message}");
                return Json(new List<object>());
            }
        }

        // API để lấy đơn hàng của user
        public async Task<IActionResult> GetMyOrders()
        {
            if (!IsLoggedIn()) return Forbid();

            try
            {
                var userId = HttpContext.Session.GetString("UserId");
                var orders = await _context.DonHangs
                    .Include(d => d.DuAn)
                    .Where(d => d.DuAn != null && d.DuAn.Ma == userId)
                    .Select(d => new
                    {
                        d.MaDH,
                        d.NgayDat,
                        d.TongTien,
                        TrangThai = d.TrangThaiDon,
                        d.HinhThucThanhToan,
                        d.TrangThaiThanhToan,
                        ProjectName = d.DuAn != null ? d.DuAn.TenDA : "N/A"
                    })
                    .OrderByDescending(d => d.NgayDat)
                    .ToListAsync();

                return Json(orders);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting user orders: {ex.Message}");
                return Json(new List<object>());
            }
        }

        #region Project Management Methods

        /// <summary>
        /// Trang quản lý dự án của user
        /// </summary>
        public async Task<IActionResult> MyProjects()
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Auth");
            }

            try
            {
                var userId = HttpContext.Session.GetString("UserId");
                var projects = await _context.DuAns
                    .Include(d => d.DanhMucDuAn)
                    .Where(d => d.Ma == userId)
                    .OrderByDescending(d => d.NgayTao)
                    .ToListAsync();

                return View(projects);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in MyProjects: {ex.Message}");
                TempData["ErrorMessage"] = "Có lỗi khi tải danh sách dự án.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Trang tạo dự án mới từ Profile
        /// </summary>
        public async Task<IActionResult> CreateProject(string? returnUrl = null)
        {
            if (!IsLoggedIn())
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
        /// Xử lý tạo dự án mới từ Profile
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateProject(DuAn model, IFormFile? hinhAnhFile, string? returnUrl = null)
        {
            try
            {
                if (!IsLoggedIn())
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
                    TienCoc = 0.0,
                    HinhAnhDA = hinhAnhPath,
                    TrangThai = "ChoDuyet",
                    NgayTao = DateTime.Now
                };

                _context.DuAns.Add(duAn);
                await _context.SaveChangesAsync();

                // Xác định URL redirect
                string redirectUrl = !string.IsNullOrEmpty(returnUrl) ? returnUrl : "/Profile/Index";

                return Json(new { 
                    success = true, 
                    message = "Tạo dự án thành công! Dự án đang chờ admin duyệt.",
                    projectId = maDA,
                    redirectUrl = redirectUrl
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating project: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        /// <summary>
        /// Trang chỉnh sửa dự án từ Profile
        /// </summary>
        public async Task<IActionResult> EditProject(string id)
        {
            try
            {
                if (string.IsNullOrEmpty(id) || !IsLoggedIn())
                {
                    return NotFound();
                }

                var userId = HttpContext.Session.GetString("UserId");
                var project = await _context.DuAns
                    .Include(da => da.DanhMucDuAn)
                    .Where(da => da.MaDA == id && da.Ma == userId)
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
                Console.WriteLine($"Error in EditProject: {ex.Message}");
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi tải dự án.";
                return RedirectToAction("MyProjects");
            }
        }

        /// <summary>
        /// Xử lý cập nhật dự án từ Profile
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> EditProject(string id, DuAn model, IFormFile? hinhAnhFile)
        {
            try
            {
                if (!IsLoggedIn())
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

                // Reset trạng thái về chờ duyệt nếu đã bị từ chối
                if (existingProject.TrangThai == "TuChoi")
                {
                    existingProject.TrangThai = "ChoDuyet";
                    existingProject.NgayDuyet = null;
                }

                await _context.SaveChangesAsync();

                return Json(new { 
                    success = true, 
                    message = "Cập nhật dự án thành công!"
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating project: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        /// <summary>
        /// Xóa dự án từ Profile
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> DeleteProject(string id)
        {
            try
            {
                if (!IsLoggedIn())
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
                Console.WriteLine($"Error deleting project: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        #endregion

        #region Private Helper Methods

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

        #endregion
    

        // Helper methods được chuyển từ AuthService vào Controller
        private string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(hashedBytes);
            }
        }

        private bool VerifyPassword(string password, string hashedPassword)
        {
            var hashOfInput = HashPassword(password);
            return hashOfInput == hashedPassword;
        }
    }
}