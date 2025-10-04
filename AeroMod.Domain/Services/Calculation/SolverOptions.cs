namespace AeroMod.Domain.Services.Calculation
{
    /// <summary>
    /// Параметры решателя вентиляционной сети.
    /// </summary>
    public class SolverOptions
    {
        /// <summary>Максимальное число итераций.</summary>
        public int MaxIterations { get; set; } = 300;

        /// <summary>Допуск по узловой невязке (м³/с).</summary>
        public double Tolerance { get; set; } = 1e-3 / 60.0;

        /// <summary>Коэффициент релаксации коррекции давлений.</summary>
        public double Relaxation { get; set; } = 0.2;

        /// <summary>Опорный узел (давление 0 Па). Если не указан — первый в модели.</summary>
        public int? ReferenceNodeId { get; set; }

        /// <summary>Использовать фактическое сопротивление при наличии.</summary>
        public bool UseFactResistanceIfProvided { get; set; } = true;

        /// <summary>Учитывать локальные потери (заслонки, регуляторы и т.п.).</summary>
        public bool EnableLocalLosses { get; set; } = true;

        /// <summary>Учитывать вентиляторы.</summary>
        public bool EnableFans { get; set; } = true;

        /// <summary>Учитывать утечки (параллельные ветви).</summary>
        public bool EnableLeaks { get; set; } = true;

        /// <summary>Учитывать естественную тягу.</summary>
        public bool EnableNaturalVent { get; set; } = true;

        /// <summary>Пересчитывать плотность воздуха для каждой ветви.</summary>
        public bool RecalculateAirDensity { get; set; } = true;

        /// <summary>Плотность наружного воздуха, кг/м³.</summary>
        public double AmbientDensity { get; set; } = 1.2;

        /// <summary>Температура наружного воздуха, °C.</summary>
        public double AmbientTemperature { get; set; } = 20.0;

        /// <summary>Атмосферное давление, Па.</summary>
        public double AmbientPressure { get; set; } = 101325.0;

        /// <summary>Вести подробный журнал расчёта по каждой ветви.</summary>
        public bool EnableDetailedLog { get; set; }

        /// <summary>Путь к файлу журнала (.logaeromod). Если не указан — формируется автоматически.</summary>
        public string? LogFilePath { get; set; }
    }
}
