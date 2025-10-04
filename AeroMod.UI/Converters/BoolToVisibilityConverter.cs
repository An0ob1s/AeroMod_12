using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace AeroMod.UI.Converters
{
    /// <summary>
    /// Конвертер, который переводит булево значение (true/false) в Visibility (Visible/Collapsed).
    /// Используется в XAML для скрытия/показа элементов, например: 
    /// Visibility="{Binding IsBusy, Converter={StaticResource BoolToVisibilityConverter}}"
    /// </summary>
    public class BoolToVisibilityConverter : IValueConverter
    {
        /// <summary>
        /// Преобразует bool → Visibility.
        /// true → Visible, false → Collapsed.
        /// </summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool flag)
            {
                return flag ? Visibility.Visible : Visibility.Collapsed;
            }
            return Visibility.Collapsed; // если пришло не bool, элемент скрываем
        }

        /// <summary>
        /// Обратное преобразование (Visibility → bool).
        /// Visible → true, Collapsed/Hidden → false.
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is Visibility v)
            {
                return v == Visibility.Visible;
            }
            return false;
        }
    }
}
