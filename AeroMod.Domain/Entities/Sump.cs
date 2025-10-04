namespace AeroMod.Domain.Entities
{
    public class Sump
    {
        public int Id { get; set; }
        public int BranchId { get; set; }
        public double Volume { get; set; } // м³
        public double CurrentLevel { get; set; } // м³
    }
}
