using System;
using System.Globalization;
using System.Windows.Data;

namespace AeroMod.UI.Converters
{
    /// <summary>
    /// Универсальный конвертер для работы с числами double.
    /// Допускает преобразование double → string (с форматированием) и обратно.
    /// Полезно для DataGrid, где требуется ввод с клавиатуры.
    /// </summary>
    public class DoubleFlexibleConverter : IValueConverter
    {
        /// <summary>
        /// Double → string (с округлением до 2 знаков).
        /// </summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is IConvertible convertible)
            {
                var number = convertible.ToDouble(culture);
                if (double.IsNaN(number) || double.IsInfinity(number))
                    return "0.00";

                return number.ToString("0.00", culture);
            }

            return "0.00";
        }

        /// <summary>
        /// string → double.
        /// Если ввод некорректен — возвращает 0.
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var text = value?.ToString();
            if (string.IsNullOrWhiteSpace(text))
                return 0.0;

            text = text.Trim();
            var decimalSeparator = culture.NumberFormat.NumberDecimalSeparator;
            if (decimalSeparator == ",")
                text = text.Replace('.', ',');
            else if (decimalSeparator == ".")
                text = text.Replace(',', '.');

            if (double.TryParse(text, NumberStyles.Any, culture, out var result))
                return result;

            return 0.0;
        }
    }
}
