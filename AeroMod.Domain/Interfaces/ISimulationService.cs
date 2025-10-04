using AeroMod.Domain.Entities;

namespace AeroMod.Domain.Interfaces
{
    /// <summary>
    /// Интерфейс для управления сценариями моделирования (пожар, затопление, отказ вентилятора и пр.)
    /// </summary>
    public interface ISimulationService
    {
        void RunFanFailureScenario(Mine mine);
        void RunFloodScenario(Mine mine);
        void RunFireScenario(Mine mine);
    }
}
