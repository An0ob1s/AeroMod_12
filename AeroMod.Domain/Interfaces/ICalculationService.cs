using AeroMod.Domain.Entities;

namespace AeroMod.Domain.Interfaces
{
    public interface ICalculationService
    {
        void SolveAirBalance(Mine mine);
    }
}
