using System.Collections.Generic;

namespace AeroMod.Domain.Entities
{
    /// <summary>
    /// Вспомогательные методы для работы с типами датчиков.
    /// </summary>
    public static class SensorTypeExtensions
    {
        private static readonly IReadOnlyDictionary<SensorType, string> DefaultUnits = new Dictionary<SensorType, string>
        {
            [SensorType.CH4] = "%",
            [SensorType.CO] = "ppm",
            [SensorType.O2] = "%",
            [SensorType.Dust] = "мг/м³",
            [SensorType.Gas] = "ppm",
            [SensorType.Temperature] = "°C",
            [SensorType.Velocity] = "м/с",
            [SensorType.Pressure] = "Па",
            [SensorType.Humidity] = "%"
        };

        /// <summary>
        /// Возвращает рекомендуемые единицы измерения для заданного типа датчика.
        /// Для неопределённого типа возвращается пустая строка, позволяя задать значение вручную.
        /// </summary>
        public static string GetDefaultUnits(this SensorType type)
        {
            return DefaultUnits.TryGetValue(type, out var units) ? units : string.Empty;
        }
    }
}
