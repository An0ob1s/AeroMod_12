namespace AeroMod.Domain.Entities
{
    /// <summary>
    /// Завал
    /// </summary>
    public class Obstruction : ObservableEntity
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
        public double Length { get; set; } // м
        public double Clearance { get; set; } // м²
        public ObstructionType Type { get; set; }
    }

    public enum ObstructionType { Каменный, Деревянный, ОбрушениеКрепи }
}
