using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace AeroMod.Domain.Entities
{
    /// <summary>
    /// Горная выработка (ветвь вентиляционной сети шахты)
    /// </summary>
    public class Branch : ObservableEntity
    {
        public int Id { get; set; }

        /// <summary>Привязка к пласту.</summary>
        public int PlastId { get; set; }

        /// <summary>Начальный узел.</summary>
        public int StartNodeId { get; set; }

        /// <summary>Конечный узел.</summary>
        public int EndNodeId { get; set; }

        /// <summary>Название выработки.</summary>
        public string Name { get; set; } = string.Empty;

        // Геометрические параметры
        public double Length { get; set; } // м

        private double _crossSectionArea;
        /// <summary>Площадь поперечного сечения, м².</summary>
        public double CrossSectionArea
        {
            get => _crossSectionArea;
            set => Set(ref _crossSectionArea, value);
        }

        private double _crossSectionWidth;
        /// <summary>Ширина выработки, м.</summary>
        public double CrossSectionWidth
        {
            get => _crossSectionWidth;
            set => Set(ref _crossSectionWidth, value);
        }

        private double _crossSectionHeight;
        /// <summary>Высота выработки, м.</summary>
        public double CrossSectionHeight
        {
            get => _crossSectionHeight;
            set => Set(ref _crossSectionHeight, value);
        }

        private double _perimeter;
        /// <summary>Периметр поперечного сечения, м.</summary>
        public double Perimeter
        {
            get => _perimeter;
            set => Set(ref _perimeter, value);
        }

        private double _calculatedPerimeter;
        /// <summary>Расчётный периметр, м.</summary>
        public double CalculatedPerimeter
        {
            get => _calculatedPerimeter;
            set => Set(ref _calculatedPerimeter, value);
        }

        private double _hydraulicDiameter;
        /// <summary>Гидравлический диаметр, м.</summary>
        public double HydraulicDiameter
        {
            get => _hydraulicDiameter;
            set => Set(ref _hydraulicDiameter, value);
        }
        public double SlopeAngle { get; set; } // °
        public SupportType SupportType { get; set; } = SupportType.Wooden;
        public BranchShape Shape { get; set; } = BranchShape.Rectangular;

        // Классификация
        public BranchCategory Category { get; set; } = BranchCategory.Подготовительная;
        public GeologyType Geology { get; set; } = GeologyType.Смешанная;
        public BranchState State { get; set; } = BranchState.Действующая;

        // Аэродинамика
        private double _resistanceCalc;
        public double ResistanceCalc
        {
            get => _resistanceCalc;
            set => Set(ref _resistanceCalc, value);
        } // Па·с²/м⁶ (расчётное)

        public double ResistanceFact { get; set; } // Па·с²/м⁶ (фактическое, ввод пользователем)

        private double _airVelocity;
        public double AirVelocity
        {
            get => _airVelocity;
            set => Set(ref _airVelocity, value);
        } // м/с

        public double QFact { get; set; } // м³/с (фактический)

        private double _qCalc;
        public double QCalc
        {
            get => _qCalc;
            set => Set(ref _qCalc, value);
        } // м³/с (расчётный)

        private double _depression;
        public double Depression
        {
            get => _depression;
            set => Set(ref _depression, value);
        } // Па

        private double _leakFlowCalc;
        public double LeakFlowCalc
        {
            get => _leakFlowCalc;
            set => Set(ref _leakFlowCalc, value);
        } // м³/с (расчётный расход утечки)

        // Газ и вода
        public double GasEmission { get; set; } // м³/с
        public double Degasification { get; set; } // %
        public double WaterFlow { get; set; } // м³/ч
        public double LeakArea { get; set; } // м²

        // Газовая обстановка (результаты расчётов)
        private double _methanePercent;
        public double MethanePercent
        {
            get => _methanePercent;
            set => Set(ref _methanePercent, value);
        }

        private double _co2Percent;
        public double CO2Percent
        {
            get => _co2Percent;
            set => Set(ref _co2Percent, value);
        }

        private double _oxygenPercent;
        public double OxygenPercent
        {
            get => _oxygenPercent;
            set => Set(ref _oxygenPercent, value);
        }

        // Дополнительные факторы
        public double Roughness { get; set; } // мм (шероховатость)
        public double LeakageCoeff { get; set; } // % (утечки)
        public double DustIndex { get; set; } // индекс пылевзрывоопасности
        public double AirTemperature { get; set; } // °C
        public double Humidity { get; set; } // %

        // -------- Алиасы для XAML биндингов --------
        public double Velocity
        {
            get => AirVelocity;
            set => AirVelocity = value;
        }

        private bool _isReverseFlow;
        public bool IsReverseFlow
        {
            get => _isReverseFlow;
            set => Set(ref _isReverseFlow, value);
        }

        public double DegasificationFlow
        {
            get => Degasification;
            set => Degasification = value;
        }

        public double Leakage
        {
            get => LeakageCoeff;
            set => LeakageCoeff = value;
        }

        public double Dust
        {
            get => DustIndex;
            set => DustIndex = value;
        }

        public double Temperature
        {
            get => AirTemperature;
            set => AirTemperature = value;
        }

        // Навигационные коллекции
        public ObservableCollection<Node> Nodes { get; set; } = new();
        public ObservableCollection<Equipment> Equipments { get; set; } = new();
        public ObservableCollection<Sensor> Sensors { get; set; } = new();
        public ObservableCollection<Obstruction> Obstructions { get; set; } = new();
        public ObservableCollection<Crosscut> Crosscuts { get; set; } = new();
        public ObservableCollection<Damper> Dampers { get; set; } = new();
        public ObservableCollection<Regulator> Regulators { get; set; } = new();
        public ObservableCollection<Fan> Fans { get; set; } = new();
        public ObservableCollection<Person> Persons { get; set; } = new();

        /// <summary>
        /// Дети для отображения в дереве (узлы, оборудование, датчики, люди, вентиляторы, перемычки).
        /// </summary>
        public IEnumerable<object> Children
        {
            get
            {
                foreach (var n in Nodes) yield return n;
                foreach (var e in Equipments) yield return e;
                foreach (var s in Sensors) yield return s;
                foreach (var p in Persons) yield return p;
                foreach (var f in Fans) yield return f;
                foreach (var d in Dampers) yield return d;
                foreach (var r in Regulators) yield return r;
            }
        }

        // Для симуляций
        public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
        public ObservableCollection<string> History { get; set; } = new();

        /// <summary>
        /// Признак потенциально опасной выработки (используется фильтрами UI).
        /// </summary>
        public bool IsCritical => MethanePercent > 2.0 || Depression > 1500 || AirTemperature > 308;
    }

    public enum SupportType
    {
        [Description("Деревянная")]
        Wooden,

        [Description("Металлическая")]
        Metal,

        [Description("Бетонная")]
        Concrete,

        [Description("Железобетонная")]
        ReinforcedConcrete,

        [Description("Смешанная")]
        Mixed,

        [Description("Смолоинъекционное упрочнение")]
        ResinInjection
    }

    public enum BranchCategory
    {
        Устье,
        Капитальная,
        Очистная,
        Подготовительная
    }

    public enum GeologyType
    {
        Уголь,
        Порода,
        Смешанная
    }

    public enum BranchState
    {
        Действующая,
        Заглушена
    }

    public enum BranchShape
    {
        [Description("Прямоугольная")]
        Rectangular,

        [Description("Круглая")]
        Circular,

        [Description("Трапециевидная")]
        Trapezoidal,

        [Description("Полигональная")]
        Polygonal,

        [Description("Сводчатая")]
        Vaulted,

        [Description("Арочная")]
        Arched
    }
}
