using System.Collections.Generic;
using AeroMod.Domain.Entities;

namespace AeroMod.Domain.Interfaces
{
    public interface IWaterService
    {
        void UpdateSumpLevel(Sump sump, List<Branch> branches, List<PumpStation> pumps, double deltaTimeHours);
        List<double> ForecastWaterLevels(Sump sump, List<Branch> branches, List<PumpStation> pumps,
                                         double totalTimeHours, double stepHours);
    }
}
