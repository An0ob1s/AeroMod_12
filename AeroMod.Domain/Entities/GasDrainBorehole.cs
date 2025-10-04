namespace AeroMod.Domain.Entities
{
    public class GasDrainBorehole : ObservableEntity
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
        public double FlowRate { get; set; } // м³/с
        public double Depression { get; set; } // Па
    }
}
