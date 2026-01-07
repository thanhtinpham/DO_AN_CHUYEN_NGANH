using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using WEBSITE_QLVLXD.Models;

namespace WEBSITE_QLVLXD.Controllers
{
    public class AuthController : Controller
    {
        private readonly AppDbContext _context;

        public AuthController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login()
        {
            // Kiểm tra session hiện tại
            if (HttpContext.Session.GetString("UserId") != null)
            {
                return RedirectToAction("Index", "Home");
            }

            // Kiểm tra cookie "Ghi nhớ đăng nhập" nếu session hết hạn
            if (Request.Cookies.ContainsKey("VLXD.RememberMe"))
            {
                var rememberToken = Request.Cookies["VLXD.RememberMe"];
                var userId = HttpContext.Session.GetString($"RememberToken_{rememberToken}");
                
                if (!string.IsNullOrEmpty(userId))
                {
                    // Tự động đăng nhập lại từ cookie
                    return RedirectToAction("AutoLogin", new { token = rememberToken });
                }
            }

            return View(new LoginViewModel 
            { 
                Email = "", 
                Password = "",
                RememberMe = false
            });
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // LINQ trực tiếp trong Controller
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Email == model.Email);

                if (user != null && VerifyPassword(model.Password, user.MatKhau ?? ""))
                {
                    // Kiểm tra trạng thái tài khoản
                    if (user.TrangThai == "KhongHoatDong")
                    {
                        ModelState.AddModelError("", "Tài khoản của bạn đã bị vô hiệu hóa. Vui lòng liên hệ quản trị viên.");
                        return View(model);
                    }

                    // Lưu thông tin user vào session với thời gian hết hạn 30 phút
                    HttpContext.Session.SetString("UserId", user.Ma);
                    HttpContext.Session.SetString("UserMa", user.Ma); // Thêm UserMa để sử dụng trong admin
                    HttpContext.Session.SetString("UserName", user.HoTen ?? "");
                    HttpContext.Session.SetString("UserEmail", user.Email ?? "");
                    HttpContext.Session.SetString("UserRole", user.Quyen ?? "Customer");
                    
                    // Lưu thời gian đăng nhập để theo dõi
                    HttpContext.Session.SetString("LoginTime", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

                    // Nếu chọn "Ghi nhớ đăng nhập", tạo cookie persistent
                    if (model.RememberMe)
                    {
                        var cookieOptions = new CookieOptions
                        {
                            Expires = DateTime.Now.AddMinutes(30), // Cookie hết hạn sau 30 phút
                            HttpOnly = true, // Chỉ truy cập qua HTTP
                            Secure = Request.IsHttps, // HTTPS khi có thể
                            SameSite = SameSiteMode.Lax, // Bảo mật CSRF
                            IsEssential = true
                        };

                        // Tạo token đơn giản để nhận diện user (không lưu thông tin nhạy cảm)
                        var rememberToken = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{user.Ma}:{DateTime.Now.Ticks}"));
                        Response.Cookies.Append("VLXD.RememberMe", rememberToken, cookieOptions);
                        
                        // Lưu mapping token -> userId vào session để xác thực
                        HttpContext.Session.SetString($"RememberToken_{rememberToken}", user.Ma);
                    }

                    TempData["SuccessMessage"] = $"Chào mừng {user.HoTen} đã đăng nhập thành công! Phiên đăng nhập sẽ hết hạn sau 30 phút.";
                    return RedirectToAction("Index", "Home");
                }
                else
                {
                    ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");
                    return View(model);
                }
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "Có lỗi xảy ra trong quá trình đăng nhập. Vui lòng thử lại.");
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult Register()
        {
            // Nếu đã đăng nhập rồi thì chuyển về trang chủ
            if (HttpContext.Session.GetString("UserId") != null)
            {
                return RedirectToAction("Index", "Home");
            }

            return View(new RegisterViewModel 
            { 
                FullName = "", 
                Email = "", 
                Password = "", 
                ConfirmPassword = "" 
            });
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // Kiểm tra email đã tồn tại chưa - LINQ trực tiếp
                if (await _context.Users.AnyAsync(u => u.Email == model.Email))
                {
                    ModelState.AddModelError("Email", "Email này đã được sử dụng.");
                    return View(model);
                }

                // Tạo mã user mới duy nhất
                var userCode = await GenerateUserCodeAsync();

                // Tạo tên đăng nhập ngắn từ email (tối đa 20 ký tự)
                var username = model.Email.Length > 20 ? model.Email.Substring(0, 20) : model.Email;
                
                // Tạo user mới
                var user = new User
                {
                    Ma = userCode,
                    HoTen = model.FullName,
                    Email = model.Email,
                    TenDangNhap = username,
                    MatKhau = HashPassword(model.Password),
                    Quyen = "Customer",
                    DiaChi = "",
                    SDT = null
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Đăng ký thành công! Vui lòng đăng nhập.";
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"=== ERROR IN REGISTER CONTROLLER ===");
                Console.WriteLine($"Message: {ex.Message}");
                Console.WriteLine($"Inner Exception: {ex.InnerException?.Message}");
                Console.WriteLine($"=====================================");
                
                ModelState.AddModelError("", "Có lỗi xảy ra trong quá trình đăng ký. Vui lòng thử lại.");
                return View(model);
            }
        }

        [HttpPost]
        public IActionResult Logout()
        {
            // Xóa cookie "Ghi nhớ đăng nhập" nếu có
            if (Request.Cookies.ContainsKey("VLXD.RememberMe"))
            {
                Response.Cookies.Delete("VLXD.RememberMe");
            }

            // Xóa tất cả session
            HttpContext.Session.Clear();
            
            TempData["SuccessMessage"] = "Đã đăng xuất thành công.";
            return RedirectToAction("Index", "Home");
        }

        /// <summary>
        /// Tự động đăng nhập từ cookie "Ghi nhớ đăng nhập"
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> AutoLogin(string token)
        {
            try
            {
                if (string.IsNullOrEmpty(token))
                {
                    return RedirectToAction("Login");
                }

                // Kiểm tra token trong session
                var userId = HttpContext.Session.GetString($"RememberToken_{token}");
                if (string.IsNullOrEmpty(userId))
                {
                    // Token không hợp lệ, xóa cookie
                    Response.Cookies.Delete("VLXD.RememberMe");
                    return RedirectToAction("Login");
                }

                // Lấy thông tin user từ database
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Ma == userId);
                if (user == null)
                {
                    // User không tồn tại, xóa cookie và session
                    Response.Cookies.Delete("VLXD.RememberMe");
                    HttpContext.Session.Remove($"RememberToken_{token}");
                    return RedirectToAction("Login");
                }

                // Tạo session mới cho user
                HttpContext.Session.SetString("UserId", user.Ma);
                HttpContext.Session.SetString("UserName", user.HoTen ?? "");
                HttpContext.Session.SetString("UserEmail", user.Email ?? "");
                HttpContext.Session.SetString("UserRole", user.Quyen ?? "Customer");
                HttpContext.Session.SetString("LoginTime", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

                TempData["SuccessMessage"] = $"Chào mừng {user.HoTen} quay trở lại! Đã tự động đăng nhập từ cookie.";
                return RedirectToAction("Index", "Home");
            }
            catch (Exception)
            {
                // Lỗi xảy ra, xóa cookie và chuyển về trang đăng nhập
                Response.Cookies.Delete("VLXD.RememberMe");
                return RedirectToAction("Login");
            }
        }

        /// <summary>
        /// Kiểm tra trạng thái phiên đăng nhập (AJAX)
        /// </summary>
        [HttpGet]
        public IActionResult CheckSession()
        {
            var userId = HttpContext.Session.GetString("UserId");
            var loginTime = HttpContext.Session.GetString("LoginTime");
            
            if (string.IsNullOrEmpty(userId))
            {
                return Json(new { 
                    isLoggedIn = false, 
                    message = "Phiên đăng nhập đã hết hạn" 
                });
            }

            // Tính thời gian còn lại
            if (DateTime.TryParse(loginTime, out var loginDateTime))
            {
                var timeRemaining = TimeSpan.FromMinutes(30) - (DateTime.Now - loginDateTime);
                if (timeRemaining.TotalSeconds <= 0)
                {
                    HttpContext.Session.Clear();
                    return Json(new { 
                        isLoggedIn = false, 
                        message = "Phiên đăng nhập đã hết hạn sau 30 phút" 
                    });
                }

                return Json(new { 
                    isLoggedIn = true, 
                    timeRemaining = Math.Ceiling(timeRemaining.TotalMinutes),
                    message = $"Còn {Math.Ceiling(timeRemaining.TotalMinutes)} phút" 
                });
            }

            return Json(new { 
                isLoggedIn = true, 
                message = "Đã đăng nhập" 
            });
        }
    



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

        private async Task<string> GenerateUserCodeAsync()
        {
            string code;
            do
            {
                code = "U" + new Random().Next(100000, 999999);
            }
            while (await _context.Users.AnyAsync(u => u.Ma == code));

            return code;
        }
    }
}