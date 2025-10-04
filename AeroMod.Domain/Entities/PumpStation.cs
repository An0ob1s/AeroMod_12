namespace AeroMod.Domain.Entities
{
    public class PumpStation : ObservableEntity
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public double Capacity { get; set; } // м³/ч
        public double StartDelay { get; set; } // с
        public double Reliability { get; set; } // MTBF, ч
    }
}
