namespace AeroMod.Domain.Entities
{
    /// <summary>
    /// Перемычка
    /// </summary>
    public class Crosscut : ObservableEntity
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
        public CrosscutType Type { get; set; }
        public double Thickness { get; set; } // м
        public string Material { get; set; } = string.Empty;
        public double Resistance { get; set; } // Па·с²/м⁶
        public bool HasDoor { get; set; }
        public bool HasOpening { get; set; }
        public double PerforationArea { get; set; } // м²
        public string StrengthClass { get; set; } = string.Empty;
        public bool IsClosed { get; set; }
    }

    public enum CrosscutType { Кирпичная, Бетонная, Металлическая }
}
