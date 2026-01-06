using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBSITE_QLVLXD.Models;
using System.Text.Json;

namespace WEBSITE_QLVLXD.Controllers
{
    public class CartController : Controller
    {
        private readonly AppDbContext _context;
        private const string CART_SESSION_KEY = "Cart";

        public CartController(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Hiển thị giỏ hàng
        /// </summary>
        public IActionResult Index()
        {
            var cart = GetCart();
            return View(cart);
        }

        /// <summary>
        /// Thêm sản phẩm vào giỏ hàng (AJAX)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> AddToCart(string maSP, int soLuong = 1)
        {
            try
            {
                // Kiểm tra đăng nhập
                if (!IsUserLoggedIn())
                {
                    return Json(new { 
                        success = false, 
                        message = "Vui lòng đăng nhập để thêm sản phẩm vào giỏ hàng!",
                        requireLogin = true 
                    });
                }

                // Tìm sản phẩm
                var sanPham = await _context.SanPhams.FirstOrDefaultAsync(sp => sp.MaSP == maSP);
                if (sanPham == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy sản phẩm!" });
                }

                // Kiểm tra tồn kho
                if (sanPham.SoLuongTon.HasValue && sanPham.SoLuongTon < soLuong)
                {
                    return Json(new { success = false, message = "Sản phẩm không đủ số lượng trong kho!" });
                }

                // Tạo CartItem
                var cartItem = new CartItem
                {
                    MaSP = sanPham.MaSP,
                    TenSP = sanPham.TenSP ?? "",
                    HinhAnh = sanPham.HinhAnh ?? "",
                    GiaXuat = sanPham.GiaXuat ?? 0, // Đã sửa model thành double?
                    SoLuong = soLuong,
                    DonViTinh = sanPham.DonViTinh ?? ""
                };

                // Thêm vào giỏ hàng
                var cart = GetCart();
                cart.AddItem(cartItem);
                SaveCart(cart);

                return Json(new { 
                    success = true, 
                    message = "Đã thêm sản phẩm vào giỏ hàng!",
                    cartCount = cart.TotalItems,
                    cartTotal = cart.TotalAmount
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        /// <summary>
        /// Cập nhật số lượng sản phẩm trong giỏ
        /// </summary>
        [HttpPost]
        public IActionResult UpdateQuantity(string maSP, int soLuong)
        {
            try
            {
                var cart = GetCart();
                cart.UpdateQuantity(maSP, soLuong);
                SaveCart(cart);

                return Json(new { 
                    success = true, 
                    message = "Đã cập nhật số lượng!",
                    cartCount = cart.TotalItems,
                    cartTotal = cart.TotalAmount
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        /// <summary>
        /// Xóa sản phẩm khỏi giỏ hàng
        /// </summary>
        [HttpPost]
        public IActionResult RemoveFromCart(string maSP)
        {
            try
            {
                var cart = GetCart();
                cart.RemoveItem(maSP);
                SaveCart(cart);

                return Json(new { 
                    success = true, 
                    message = "Đã xóa sản phẩm khỏi giỏ hàng!",
                    cartCount = cart.TotalItems,
                    cartTotal = cart.TotalAmount
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        /// <summary>
        /// Xóa toàn bộ giỏ hàng
        /// </summary>
        [HttpPost]
        public IActionResult ClearCart()
        {
            try
            {
                var cart = new Cart();
                SaveCart(cart);

                return Json(new { 
                    success = true, 
                    message = "Đã xóa toàn bộ giỏ hàng!",
                    cartCount = 0,
                    cartTotal = 0
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        /// <summary>
        /// Lấy số lượng sản phẩm trong giỏ hàng (AJAX)
        /// </summary>
        [HttpGet]
        public IActionResult GetCartCount()
        {
            var cart = GetCart();
            return Json(new { 
                cartCount = cart.TotalItems,
                cartTotal = cart.TotalAmount
            });
        }

        #region Private Methods

        /// <summary>
        /// Lấy giỏ hàng từ session
        /// </summary>
        private Cart GetCart()
        {
            var cartJson = HttpContext.Session.GetString(CART_SESSION_KEY);
            if (string.IsNullOrEmpty(cartJson))
            {
                return new Cart();
            }

            try
            {
                return JsonSerializer.Deserialize<Cart>(cartJson) ?? new Cart();
            }
            catch
            {
                return new Cart();
            }
        }

        /// <summary>
        /// Lưu giỏ hàng vào session
        /// </summary>
        private void SaveCart(Cart cart)
        {
            var cartJson = JsonSerializer.Serialize(cart);
            HttpContext.Session.SetString(CART_SESSION_KEY, cartJson);
        }

        /// <summary>
        /// Kiểm tra người dùng đã đăng nhập chưa
        /// </summary>
        private bool IsUserLoggedIn()
        {
            return HttpContext.Session.GetString("UserId") != null;
        }

        #endregion
    }
}