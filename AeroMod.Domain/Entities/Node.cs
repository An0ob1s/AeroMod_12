namespace AeroMod.Domain.Entities
{
    /// <summary>
    /// Узел вентиляционной сети.
    /// </summary>
    public class Node : ObservableEntity
    {
        public int Id { get; set; }

        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }

        public enum NodeType { Устье, Сопряжение, Венткамерa, Прочее }
        public NodeType Type { get; set; }

        /// <summary>
        /// Давление в узле (Па), результат расчёта.
        /// </summary>
        private double _pressure;
        public double Pressure
        {
            get => _pressure;
            set => Set(ref _pressure, value);
        }

        private double _airVelocity;
        public double AirVelocity
        {
            get => _airVelocity;
            set => Set(ref _airVelocity, value);
        }
    }
}
