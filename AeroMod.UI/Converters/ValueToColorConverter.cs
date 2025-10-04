using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace AeroMod.UI.Converters
{
    /// <summary>
    /// Конвертер для отображения значений чисел цветом.
    /// Пример: отрицательные значения → красный, положительные → зелёный.
    /// Можно использовать в DataGrid для раскраски ячеек.
    /// </summary>
    public class ValueToColorConverter : IValueConverter
    {
        /// <summary>
        /// Преобразует число → цвет кисти (Brush).
        /// </summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double d)
            {
                if (d < 0) return Brushes.Red;
                if (d > 0) return Brushes.Green;
                return Brushes.Black;
            }
            if (value is int i)
            {
                if (i < 0) return Brushes.Red;
                if (i > 0) return Brushes.Green;
                return Brushes.Black;
            }
            return Brushes.Black;
        }

        /// <summary>
        /// Обратное преобразование не используется.
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException("ValueToColorConverter поддерживает только Convert.");
        }
    }
}
