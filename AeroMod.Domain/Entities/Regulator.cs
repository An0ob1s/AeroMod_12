namespace AeroMod.Domain.Entities
{
    /// <summary>
    /// Регулятор расхода воздуха (задвижка, клапан и т.п.).
    /// </summary>
    public class Regulator : ObservableEntity
    {
        public int Id { get; set; }
        public int BranchId { get; set; }

        /// <summary>Коэффициент расхода (Cd).</summary>
        public double DischargeCoefficient
        {
            get => _dischargeCoefficient;
            set => Set(ref _dischargeCoefficient, value);
        }

        /// <summary>Площадь проёма, м².</summary>
        public double OpenArea
        {
            get => _openArea;
            set => Set(ref _openArea, value);
        }

        /// <summary>Степень открытия, 0..1.</summary>
        public double Opening
        {
            get => _opening;
            set => Set(ref _opening, value);
        }

        /// <summary>Тип регулятора (для конфигураций ζ/Cd).</summary>
        public string Type
        {
            get => _type;
            set => Set(ref _type, value);
        }

        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }

        private double _dischargeCoefficient = 0.62;
        private double _openArea = 0.5;
        private double _opening = 1.0;
        private string _type = string.Empty;
    }
}
