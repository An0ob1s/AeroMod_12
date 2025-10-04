using System;
using System.Globalization;
using System.Windows.Data;

namespace AeroMod.UI.Converters
{
    /// <summary>
    /// Конвертер для гибкой работы с процентами (например, ширина столбца таблицы).
    /// Получает число double (например, 0.25) и переводит в проценты (25).
    /// Используется для визуальных элементов, где удобнее показывать/редактировать проценты.
    /// </summary>
    public class PercentFlexibleConverter : IValueConverter
    {
        /// <summary>
        /// Double (0..1) → процент (0..100).
        /// </summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is IConvertible convertible)
            {
                var number = convertible.ToDouble(culture);
                if (double.IsNaN(number) || double.IsInfinity(number))
                    return "0.00";

                return (number * 100.0).ToString("0.00", culture);
            }

            return "0.00";
        }

        /// <summary>
        /// Процент (0..100) → Double (0..1).
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double d)
                return d / 100.0;

            var text = value?.ToString();
            if (string.IsNullOrWhiteSpace(text))
                return 0.0;

            text = text.Trim();
            var decimalSeparator = culture.NumberFormat.NumberDecimalSeparator;
            if (decimalSeparator == ",")
                text = text.Replace('.', ',');
            else if (decimalSeparator == ".")
                text = text.Replace(',', '.');

            if (double.TryParse(text, NumberStyles.Any, culture, out double res))
                return res / 100.0;
            return 0;
        }
    }
}
