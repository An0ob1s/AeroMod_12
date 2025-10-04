using AeroMod.Domain.Entities;
using AeroMod.Domain.Services;

namespace AeroMod.Domain.Interfaces
{
    public interface IGasService
    {
        GasResult CalculateGasDistribution(Mine mine);
    }
}
