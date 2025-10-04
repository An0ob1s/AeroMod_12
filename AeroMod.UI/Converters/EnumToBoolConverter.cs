using System;
using System.Globalization;
using System.Windows.Data;

namespace AeroMod.UI.Converters
{
    /// <summary>
    /// Конвертер для связывания перечислений (enum) с RadioButton или CheckBox.
    /// Пример использования:
    /// <RadioButton Content="Работает" 
    ///              IsChecked="{Binding State, Converter={StaticResource EnumToBoolConverter}, ConverterParameter=Working}" />
    /// Где State – это enum (например, FanState), а "Working" – имя конкретного значения enum.
    /// </summary>
    public class EnumToBoolConverter : IValueConverter
    {
        /// <summary>
        /// Enum → bool.
        /// Возвращает true, если текущее значение enum совпадает с параметром.
        /// </summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null || parameter == null) return false;

            string enumValue = value.ToString();
            string targetValue = parameter.ToString();

            return enumValue.Equals(targetValue, StringComparison.InvariantCultureIgnoreCase);
        }

        /// <summary>
        /// bool → Enum.
        /// Если RadioButton выбран (true), возвращает enum-поле, указанное в ConverterParameter.
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (parameter == null) return null;
            if ((bool)value)
            {
                return Enum.Parse(targetType, parameter.ToString());
            }
            return null;
        }
    }
}
