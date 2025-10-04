using AeroMod.Domain.Entities;

namespace AeroMod.Domain.Interfaces
{
    /// <summary>
    /// Конфигурация локальных сопротивлений (ζ, Cd) из appsettings.json.
    /// </summary>
    public interface ILossConfigService
    {
        double GetDamperZeta(Damper damper);
        double GetRegulatorCd(Regulator regulator);
        double GetCrosscutZeta(Crosscut crosscut);
        double GetObstructionZeta(Obstruction obstruction);
        double GetLeakCd();
    }
}
