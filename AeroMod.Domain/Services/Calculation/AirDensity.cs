using System;

namespace AeroMod.Domain.Services.Calculation
{
    /// <summary>
    /// Расчёт фактической плотности воздуха с учётом температуры, влажности и содержания метана.
    /// Упрощённая модель, достаточная для инженерной оценки.
    /// </summary>
    public static class AirDensity
    {
        public static double Compute(double temperatureC, double methanePercent, double humidityPercent, double pressurePa = 101325.0)
        {
            var tempK = Math.Max(173.0, 273.15 + temperatureC); // ограничим от переохлаждения
            var dryAirDensity = pressurePa / (287.05 * tempK);

            var methane = Math.Clamp(methanePercent / 100.0, 0.0, 0.8);
            var humidity = Math.Clamp(humidityPercent / 100.0, 0.0, 1.0);

            // Коэффициенты подобраны так, чтобы при росте CH₄ и влажности плотность снижалась.
            var compositionFactor = 1.0 - methane * 0.25 - humidity * 0.05;
            var density = dryAirDensity * compositionFactor;

            return Math.Clamp(density, 0.6, 1.6);
        }
    }
}
