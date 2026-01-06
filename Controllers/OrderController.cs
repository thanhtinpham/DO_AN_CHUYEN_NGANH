using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEBSITE_QLVLXD.Models;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using System.Data;

namespace WEBSITE_QLVLXD.Controllers
{
    public class OrderController : Controller
    {
        private readonly AppDbContext _context;
        private const string CART_SESSION_KEY = "Cart";

        public OrderController(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Trang chọn dự án để đặt hàng
        /// </summary>
        public async Task<IActionResult> Checkout()
        {
            // Kiểm tra đăng nhập
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login", "Auth");
            }

            // Kiểm tra giỏ hàng
            var cart = GetCart();
            if (!cart.Items.Any())
            {
                TempData["Error"] = "Giỏ hàng trống! Vui lòng thêm sản phẩm trước khi đặt hàng.";
                return RedirectToAction("Index", "Cart");
            }

            // Lấy danh sách dự án của user
            var userId = HttpContext.Session.GetString("UserId");
            var projects = await _context.DuAns
                .Where(da => da.Ma == userId)
                .Include(da => da.DanhMucDuAn)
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
                .OrderByDescending(da => da.MaDA)
                .ToListAsync();

            ViewBag.Cart = cart;
            ViewBag.Projects = projects;

            return View();
        }

        /// <summary>
        /// Xử lý đặt hàng sử dụng stored procedure có kiểm tra tồn kho
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> PlaceOrder(string maDA)
        {
            try
            {
                // Kiểm tra đăng nhập
                if (!IsUserLoggedIn())
                {
                    return Json(new { success = false, message = "Vui lòng đăng nhập!" });
                }

                // Kiểm tra dự án
                var project = await _context.DuAns
                    .Where(da => da.MaDA == maDA)
                    .Select(da => new DuAn
                    {
                        MaDA = da.MaDA,
                        Ma = da.Ma,
                        MaDMDA = da.MaDMDA,
                        TenDA = da.TenDA,
                        DiaDiem = da.DiaDiem,
                        ThongTin = da.ThongTin,
                        TienCoc = da.TienCoc,
                        HinhAnhDA = da.HinhAnhDA
                    })
                    .FirstOrDefaultAsync();
                if (project == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy dự án!" });
                }

                // Lấy giỏ hàng
                var cart = GetCart();
                if (!cart.Items.Any())
                {
                    return Json(new { success = false, message = "Giỏ hàng trống!" });
                }

                // Tạo DataTable cho items (Table-Valued Parameter)
                var itemsTable = new DataTable();
                itemsTable.Columns.Add("MaSP", typeof(string));
                itemsTable.Columns.Add("SoLuong", typeof(int));

                foreach (var item in cart.Items)
                {
                    itemsTable.Rows.Add(item.MaSP, item.SoLuong);
                }

                // Gọi stored procedure sp_PlaceOrder_WithInventoryCheck
                var maDaParam = new SqlParameter("@MaDA", SqlDbType.NVarChar, 20) { Value = maDA };
                var itemsParam = new SqlParameter("@Items", SqlDbType.Structured) 
                { 
                    Value = itemsTable,
                    TypeName = "TVP_OrderItem"
                };

                // Thực hiện stored procedure bằng raw SQL để tránh lỗi mapping
                var connectionString = _context.Database.GetConnectionString();
                OrderResult? orderResult = null;
                
                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    
                    using (var command = new SqlCommand("sp_PlaceOrder_WithInventoryCheck", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.Parameters.Add(new SqlParameter("@MaDA", SqlDbType.NVarChar, 20) { Value = maDA });
                        command.Parameters.Add(new SqlParameter("@Items", SqlDbType.Structured) 
                        { 
                            Value = itemsTable,
                            TypeName = "TVP_OrderItem"
                        });

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                orderResult = new OrderResult
                                {
                                    Status = reader.GetString("Status")
                                };

                                // Map các cột tùy theo Status
                                if (orderResult.Status == "SUCCESS")
                                {
                                    orderResult.MaDonHang = reader.IsDBNull("MaDonHang") ? null : reader.GetString("MaDonHang");
                                    orderResult.TongTien = reader.IsDBNull("TongTien") ? null : reader.GetDecimal("TongTien");
                                    orderResult.TrangThaiDon = reader.IsDBNull("TrangThaiDon") ? null : reader.GetString("TrangThaiDon");
                                    orderResult.TrangThaiThanhToan = reader.IsDBNull("TrangThaiThanhToan") ? null : reader.GetString("TrangThaiThanhToan");
                                    orderResult.RequireDeposit = reader.IsDBNull("RequireDeposit") ? null : reader.GetBoolean("RequireDeposit");
                                    orderResult.DepositAmount = reader.IsDBNull("DepositAmount") ? null : reader.GetDecimal("DepositAmount");
                                }
                                else if (orderResult.Status == "INSUFFICIENT_STOCK")
                                {
                                    orderResult.MaSP = reader.IsDBNull("MaSP") ? null : reader.GetString("MaSP");
                                    orderResult.TenSP = reader.IsDBNull("TenSP") ? null : reader.GetString("TenSP");
                                    orderResult.SoLuongYeuCau = reader.IsDBNull("SoLuongYeuCau") ? null : reader.GetInt32("SoLuongYeuCau");
                                    orderResult.SoLuongTon = reader.IsDBNull("SoLuongTon") ? null : reader.GetInt32("SoLuongTon");
                                    orderResult.SoLuongThieu = reader.IsDBNull("SoLuongThieu") ? null : reader.GetInt32("SoLuongThieu");
                                }
                            }
                        }
                    }
                }
                if (orderResult == null)
                {
                    return Json(new { success = false, message = "Có lỗi xảy ra khi tạo đơn hàng!" });
                }

                // Kiểm tra kết quả
                if (orderResult.Status == "INSUFFICIENT_STOCK")
                {
                    // Trường hợp không đủ hàng - cần đọc tất cả records
                    var insufficientItems = new List<object>();
                    
                    // Reset connection để đọc lại từ đầu
                    using (var connection2 = new SqlConnection(connectionString))
                    {
                        await connection2.OpenAsync();
                        
                        using (var command2 = new SqlCommand("sp_PlaceOrder_WithInventoryCheck", connection2))
                        {
                            command2.CommandType = CommandType.StoredProcedure;
                            command2.Parameters.Add(new SqlParameter("@MaDA", SqlDbType.NVarChar, 20) { Value = maDA });
                            command2.Parameters.Add(new SqlParameter("@Items", SqlDbType.Structured) 
                            { 
                                Value = itemsTable,
                                TypeName = "TVP_OrderItem"
                            });

                            using (var reader2 = await command2.ExecuteReaderAsync())
                            {
                                while (await reader2.ReadAsync())
                                {
                                    insufficientItems.Add(new
                                    {
                                        maSP = reader2.IsDBNull("MaSP") ? null : reader2.GetString("MaSP"),
                                        tenSP = reader2.IsDBNull("TenSP") ? null : reader2.GetString("TenSP"),
                                        soLuongYeuCau = reader2.IsDBNull("SoLuongYeuCau") ? 0 : reader2.GetInt32("SoLuongYeuCau"),
                                        soLuongTon = reader2.IsDBNull("SoLuongTon") ? 0 : reader2.GetInt32("SoLuongTon"),
                                        soLuongThieu = reader2.IsDBNull("SoLuongThieu") ? 0 : reader2.GetInt32("SoLuongThieu")
                                    });
                                }
                            }
                        }
                    }

                    return Json(new { 
                        success = false, 
                        message = "Một số sản phẩm không đủ tồn kho!",
                        insufficientItems = insufficientItems
                    });
                }

                if (orderResult.Status == "SUCCESS")
                {
                    // Xóa giỏ hàng sau khi đặt hàng thành công
                    HttpContext.Session.Remove(CART_SESSION_KEY);

                    return Json(new
                    {
                        success = true,
                        orderId = orderResult.MaDonHang,
                        totalAmount = orderResult.TongTien ?? 0,
                        requireDeposit = orderResult.RequireDeposit ?? false,
                        depositAmount = orderResult.DepositAmount ?? 0,
                        message = (orderResult.RequireDeposit ?? false) ? 
                            $"Đặt hàng thành công! Vui lòng thanh toán cọc {orderResult.DepositAmount ?? 0:N0} VNĐ." :
                            "Đặt hàng và trừ kho thành công!"
                    });
                }

                return Json(new { success = false, message = "Có lỗi không xác định!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        /// <summary>
        /// Xác nhận thanh toán cọc 30% và trừ kho
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ConfirmDeposit(string maDH)
        {
            try
            {
                // Kiểm tra đăng nhập
                var userId = HttpContext.Session.GetString("UserId");
                if (string.IsNullOrEmpty(userId))
                {
                    return Json(new { success = false, message = "Vui lòng đăng nhập!" });
                }

                // Kiểm tra quyền sở hữu đơn hàng
                var order = await _context.DonHangs
                    .Include(d => d.DuAn)
                    .FirstOrDefaultAsync(d => d.MaDH == maDH);

                if (order == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng!" });
                }

                if (order.DuAn?.Ma != userId)
                {
                    return Json(new { success = false, message = "Bạn không có quyền thực hiện thao tác này!" });
                }

                // Sử dụng raw SQL để tránh lỗi mapping
                var connectionString = _context.Database.GetConnectionString();
                DepositResult? depositResult = null;
                
                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    
                    using (var command = new SqlCommand("sp_ConfirmDeposit30_WithInventoryDeduction", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.Parameters.Add(new SqlParameter("@MaDH", SqlDbType.NVarChar, 50) { Value = maDH });

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                depositResult = new DepositResult
                                {
                                    Status = reader.GetString("Status"),
                                    MaDonHang = reader.IsDBNull("MaDonHang") ? null : reader.GetString("MaDonHang"),
                                    TienCoc = reader.IsDBNull("TienCoc") ? 0 : reader.GetDecimal("TienCoc"),
                                    ThongBao = reader.IsDBNull("ThongBao") ? null : reader.GetString("ThongBao")
                                };
                            }
                        }
                    }
                }

                if (depositResult?.Status == "SUCCESS")
                {
                    return Json(new
                    {
                        success = true,
                        message = depositResult.ThongBao ?? "Xác nhận cọc thành công!",
                        depositAmount = depositResult.TienCoc
                    });
                }

                return Json(new { success = false, message = depositResult?.ThongBao ?? "Có lỗi xảy ra khi xác nhận cọc!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        /// <summary>
        /// Hủy đơn hàng (khách hàng)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CancelOrder(string maDH)
        {
            try
            {
                // Kiểm tra đăng nhập
                var userId = HttpContext.Session.GetString("UserId");
                if (string.IsNullOrEmpty(userId))
                {
                    return Json(new { success = false, message = "Vui lòng đăng nhập!" });
                }

                // Sử dụng stored procedure để hủy đơn hàng và hoàn trả kho
                var connectionString = _context.Database.GetConnectionString();
                
                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    
                    using (var command = new SqlCommand("sp_CancelOrderAndRestoreInventory", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.Parameters.Add(new SqlParameter("@MaDH", SqlDbType.NVarChar, 50) { Value = maDH });
                        command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.NVarChar, 10) { Value = userId });

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                var status = reader.GetString("Status");
                                var thongBao = reader.GetString("ThongBao");
                                var soSanPhamHoanTra = reader.GetInt32("SoSanPhamHoanTra");
                                var tienCoc = reader.GetDecimal("TienCoc");
                                var hasDeposit = reader.GetBoolean("HasDeposit");

                                if (status == "SUCCESS")
                                {
                                    return Json(new
                                    {
                                        success = true,
                                        message = thongBao,
                                        hasDeposit = hasDeposit,
                                        depositAmount = tienCoc,
                                        restoredItems = soSanPhamHoanTra
                                    });
                                }
                                else
                                {
                                    return Json(new { success = false, message = thongBao });
                                }
                            }
                        }
                    }
                }

                return Json(new { success = false, message = "Có lỗi xảy ra khi hủy đơn hàng!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        /// <summary>
        /// Trừ kho thủ công cho đơn hàng đã thanh toán (Admin)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> DeductInventory(string maDH)
        {
            try
            {
                // Kiểm tra quyền admin
                if (HttpContext.Session.GetString("UserRole") != "Admin")
                {
                    return Json(new { success = false, message = "Không có quyền thực hiện!" });
                }

                var maDHParam = new SqlParameter("@MaDH", SqlDbType.NVarChar, 50) { Value = maDH };

                // Gọi stored procedure trừ kho
                var result = await _context.Database
                    .SqlQueryRaw<InventoryResult>("EXEC sp_DeductInventoryAfterPayment @MaDH", maDHParam)
                    .ToListAsync();

                var inventoryResult = result.FirstOrDefault();
                if (inventoryResult?.Status == "SUCCESS")
                {
                    return Json(new
                    {
                        success = true,
                        message = inventoryResult.ThongBao,
                        processedItems = inventoryResult.SoSanPhamDaTru
                    });
                }

                return Json(new { 
                    success = false, 
                    message = inventoryResult?.ThongBao ?? "Có lỗi xảy ra khi trừ kho!" 
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        /// <summary>
        /// Hủy đơn hàng và hoàn trả kho (Admin)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CancelOrderAndRestoreInventory(string maDH)
        {
            try
            {
                // Kiểm tra quyền admin
                if (HttpContext.Session.GetString("UserRole") != "Admin")
                {
                    return Json(new { success = false, message = "Không có quyền thực hiện!" });
                }

                var maDHParam = new SqlParameter("@MaDH", SqlDbType.NVarChar, 50) { Value = maDH };

                // Gọi stored procedure hoàn trả kho
                var result = await _context.Database
                    .SqlQueryRaw<RestoreResult>("EXEC sp_RestoreInventoryOnCancel @MaDH", maDHParam)
                    .ToListAsync();

                var restoreResult = result.FirstOrDefault();
                if (restoreResult?.Status == "SUCCESS")
                {
                    return Json(new
                    {
                        success = true,
                        message = restoreResult.ThongBao
                    });
                }

                return Json(new { success = false, message = "Có lỗi xảy ra khi hủy đơn!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        /// <summary>
        /// Xem chi tiết đơn hàng
        /// </summary>
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            var donHang = await _context.DonHangs
                .Include(dh => dh.DuAn)
                .Include(dh => dh.ChiTietDonHangs)
                .FirstOrDefaultAsync(dh => dh.MaDH == id);

            if (donHang == null)
            {
                return NotFound();
            }

            return View(donHang);
        }

        /// <summary>
        /// Danh sách đơn hàng của user
        /// </summary>
        public async Task<IActionResult> MyOrders()
        {
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login", "Auth");
            }

            var userId = HttpContext.Session.GetString("UserId");
            var orders = await _context.DonHangs
                .Include(dh => dh.DuAn)
                .Where(dh => dh.DuAn!.Ma == userId)
                .OrderByDescending(dh => dh.NgayDat)
                .ToListAsync();

            return View(orders);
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
        /// Xóa giỏ hàng
        /// </summary>
        private void ClearCart()
        {
            HttpContext.Session.Remove(CART_SESSION_KEY);
        }

        /// <summary>
        /// Kiểm tra đăng nhập
        /// </summary>
        private bool IsUserLoggedIn()
        {
            return HttpContext.Session.GetString("UserId") != null;
        }

        #endregion
    }
}
