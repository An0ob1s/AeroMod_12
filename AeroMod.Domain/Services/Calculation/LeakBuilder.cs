using System;
using AeroMod.Domain.Entities;
using AeroMod.Domain.Interfaces;

namespace AeroMod.Domain.Services.Calculation
{
    /// <summary>
    /// Построитель эквивалентного сопротивления для утечек (параллельная ветвь).
    /// </summary>
    public class LeakBuilder
    {
        private readonly ILossConfigService _lossConfig;

        public LeakBuilder(ILossConfigService lossConfig)
        {
            _lossConfig = lossConfig ?? throw new ArgumentNullException(nameof(lossConfig));
        }

        /// <summary>
        /// Возвращает эквивалентное сопротивление утечки (Па·(м³/с)^-2).
        /// Если утечек нет — <see cref="double.PositiveInfinity"/>.
        /// </summary>
        public double Build(Branch branch, double density)
        {
            if (branch == null) return double.PositiveInfinity;
            if (branch.LeakArea <= 0)
                return double.PositiveInfinity;

            var cd = Math.Max(_lossConfig.GetLeakCd(), 0.1);
            var area = Math.Max(branch.LeakArea, 1e-4);

            // ΔP = (Q/(Cd·A))^2 * ρ/2 => R = ρ / (2 * Cd^2 * A^2)
            return density / (2.0 * cd * cd * area * area);
        }
    }
}
