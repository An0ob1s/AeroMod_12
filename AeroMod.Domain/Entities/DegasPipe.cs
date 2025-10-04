namespace AeroMod.Domain.Entities
{
    public class DegasPipe : ObservableEntity
    {
        public int Id { get; set; }
        public int StartNodeId { get; set; }
        public int EndNodeId { get; set; }
        public double Length { get; set; } // м
        public double Diameter { get; set; } // мм
        public double Resistance { get; set; } // Па·с²/м⁶
    }
}
