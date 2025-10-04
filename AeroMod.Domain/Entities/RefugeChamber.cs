namespace AeroMod.Domain.Entities
{
    /// <summary>
    /// Камера-укрытие
    /// </summary>
    public class RefugeChamber : ObservableEntity
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
        public int Capacity { get; set; }
        public double AutonomyTime { get; set; } // ч
        public double AirReserve { get; set; } // м³
        public double WaterReserve { get; set; } // л
        public double TemperatureLimit { get; set; } // °C
        public double PressureLimit { get; set; } // Па
        public bool Communication { get; set; }
    }
}
