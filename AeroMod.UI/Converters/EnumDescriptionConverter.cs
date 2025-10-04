using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Windows.Data;

namespace AeroMod.UI.Converters
{
    /// <summary>
    /// Конвертер для отображения enum в более удобном виде (с описанием).
    /// Если у enum-поля задан атрибут [Description("текст")], то вернется именно этот текст.
    /// Если атрибута нет – возвращается имя enum-поля.
    /// Пример:
    /// public enum FanState
    /// {
    ///     [Description("Работает")] Working,
    ///     [Description("Выключен")] Stopped
    /// }
    /// В UI будет показано "Работает" вместо "Working".
    /// </summary>
    public class EnumDescriptionConverter : IValueConverter
    {
        /// <summary>
        /// Enum → string (с учетом Description).
        /// </summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null) return string.Empty;

            FieldInfo field = value.GetType().GetField(value.ToString());
            if (field != null)
            {
                DescriptionAttribute attribute = field.GetCustomAttributes(typeof(DescriptionAttribute), false)
                                                      .FirstOrDefault() as DescriptionAttribute;
                if (attribute != null)
                {
                    return attribute.Description;
                }
            }
            return value.ToString();
        }

        /// <summary>
        /// string → Enum.
        /// Ищет по имени поля или по Description.
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null) return null;

            foreach (var field in targetType.GetFields())
            {
                // проверяем [Description]
                var attribute = field.GetCustomAttributes(typeof(DescriptionAttribute), false)
                                     .FirstOrDefault() as DescriptionAttribute;
                if (attribute != null && attribute.Description == value.ToString())
                {
                    return Enum.Parse(targetType, field.Name);
                }
                // проверяем имя поля
                if (field.Name == value.ToString())
                {
                    return Enum.Parse(targetType, field.Name);
                }
            }
            return null;
        }
    }
}
