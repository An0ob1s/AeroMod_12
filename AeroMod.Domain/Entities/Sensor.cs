namespace AeroMod.Domain.Entities
{
    /// <summary>Датчик (газ, температура, скорость и т.д.)</summary>
    public class Sensor
    {
        public int Id { get; set; }
        public int BranchId { get; set; }

        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }

        public SensorType Type { get; set; }

        /// <summary>Текущее значение</summary>
        public double Value { get; set; }

        /// <summary>Единицы измерения (Па, м/с, % и т.д.)</summary>
        public string Units { get; set; } = string.Empty;

        /// <summary>Тэг или идентификатор</summary>
        public string Tag { get; set; } = string.Empty;

        /// <summary>Порог срабатывания аварии</summary>
        public double AlarmThreshold { get; set; }

        /// <summary>Окно усреднения (сек)</summary>
        public double AvgWindow { get; set; }

        /// <summary>Надежность (0..1)</summary>
        public double Reliability { get; set; }
        public double Threshold { get; set; }
    }
}
