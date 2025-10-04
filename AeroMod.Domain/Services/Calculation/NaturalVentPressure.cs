using System;

namespace AeroMod.Domain.Services.Calculation
{
    /// <summary>
    /// Расчёт естественной тяги между двумя узлами.
    /// </summary>
    public static class NaturalVentPressure
    {
        private const double G = 9.80665;

        /// <summary>
        /// Возвращает дополнительный перепад давления (Па), возникающий из-за разности отметок узлов
        /// и отличия плотности воздуха в выработке от наружной.
        /// Положительный знак соответствует тяге от стартового узла к конечному.
        /// </summary>
        public static double Compute(double branchDensity, double ambientDensity, double startElevation, double endElevation)
        {
            var deltaZ = endElevation - startElevation;
            var densityDiff = Math.Clamp(ambientDensity - branchDensity, -1.0, 1.0);
            return densityDiff * G * deltaZ;
        }
    }
}
