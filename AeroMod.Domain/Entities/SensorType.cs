using System.ComponentModel;

namespace AeroMod.Domain.Entities
{
    /// <summary>Типы датчиков</summary>
    public enum SensorType
    {
        [Description("Неизвестный")]
        Unknown = 0,

        // Газовый контроль
        [Description("Метан (CH₄)")]
        CH4 = 1,

        [Description("Угарный газ (CO)")]
        CO = 2,

        [Description("Кислород (O₂)")]
        O2 = 3,

        [Description("Пылевое загрязнение")]
        Dust = 4,

        [Description("Газ (обобщённый)")]
        Gas = 5,

        // Параметры среды
        [Description("Температура")]
        Temperature = 6,

        [Description("Скорость воздуха")]
        Velocity = 7,

        [Description("Давление")]
        Pressure = 8,

        [Description("Влажность")]
        Humidity = 9
    }
}
