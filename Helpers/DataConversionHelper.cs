using System;

namespace WEBSITE_QLVLXD.Helpers
{
    public static class DataConversionHelper
    {
        /// <summary>
        /// Chuyển đổi an toàn từ object sang decimal nullable
        /// </summary>
        /// <param name="value">Giá trị cần chuyển đổi</param>
        /// <returns>Decimal nullable hoặc null nếu không thể chuyển đổi</returns>
        public static decimal? SafeConvertToDecimal(object? value)
        {
            if (value == null || value == DBNull.Value)
                return null;

            try
            {
                // Nếu đã là decimal
                if (value is decimal decimalValue)
                    return decimalValue;

                // Nếu là double
                if (value is double doubleValue)
                    return (decimal)doubleValue;

                // Nếu là float
                if (value is float floatValue)
                    return (decimal)floatValue;

                // Nếu là string
                if (value is string stringValue && decimal.TryParse(stringValue, out decimal parsedValue))
                    return parsedValue;

                // Thử chuyển đổi từ các kiểu khác
                return Convert.ToDecimal(value);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Chuyển đổi an toàn từ object sang int nullable
        /// </summary>
        /// <param name="value">Giá trị cần chuyển đổi</param>
        /// <returns>Int nullable hoặc null nếu không thể chuyển đổi</returns>
        public static int? SafeConvertToInt(object? value)
        {
            if (value == null || value == DBNull.Value)
                return null;

            try
            {
                if (value is int intValue)
                    return intValue;

                if (value is string stringValue && int.TryParse(stringValue, out int parsedValue))
                    return parsedValue;

                return Convert.ToInt32(value);
            }
            catch
            {
                return null;
            }
        }
    }
}