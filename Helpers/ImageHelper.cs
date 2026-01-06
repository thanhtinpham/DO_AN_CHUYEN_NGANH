namespace WEBSITE_QLVLXD.Helpers
{
    public static class ImageHelper
    {
        /// <summary>
        /// Chuyển đổi đường dẫn ảnh từ format Windows sang Web format
        /// </summary>
        /// <param name="imagePath">Đường dẫn ảnh từ database</param>
        /// <returns>Đường dẫn ảnh phù hợp cho web</returns>
        public static string GetWebImagePath(string? imagePath)
        {
            if (string.IsNullOrEmpty(imagePath))
                return "/images/placeholder.jpg"; // Ảnh mặc định nếu không có ảnh

            // Loại bỏ dấu ngoặc kép thừa và khoảng trắng
            var cleanPath = imagePath.Trim().Trim('"').Trim();
            
            if (string.IsNullOrEmpty(cleanPath))
                return "/images/placeholder.jpg";

            // Chuyển backslash thành forward slash
            var webPath = cleanPath.Replace('\\', '/');
            
            // Đảm bảo bắt đầu bằng /
            if (!webPath.StartsWith('/'))
                webPath = '/' + webPath;

            return webPath;
        }

        /// <summary>
        /// Kiểm tra file ảnh có tồn tại không
        /// </summary>
        /// <param name="imagePath">Đường dẫn ảnh</param>
        /// <param name="webRootPath">Đường dẫn wwwroot</param>
        /// <returns>True nếu file tồn tại</returns>
        public static bool ImageExists(string? imagePath, string webRootPath)
        {
            if (string.IsNullOrEmpty(imagePath))
                return false;

            var webPath = GetWebImagePath(imagePath);
            var physicalPath = Path.Combine(webRootPath, webPath.TrimStart('/'));
            
            return File.Exists(physicalPath);
        }
    }
}