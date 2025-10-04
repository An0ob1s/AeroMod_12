using System;

namespace AeroMod.Domain.Services.Calculation
{
    /// <summary>
    /// Расчёт динамической вязкости воздуха (Па·с) по формуле Сазерленда.
    /// </summary>
    internal static class AirViscosity
    {
        private const double ReferenceTemperatureK = 273.15; // K
        private const double ReferenceViscosity = 1.716e-5;   // Па·с при 273.15 K
        private const double SutherlandConstant = 111.0;      // K

        public static double Calculate(double temperatureC)
        {
            var temperatureK = Math.Clamp(temperatureC + 273.15, 180.0, 373.0);
            var numerator = ReferenceViscosity * Math.Pow(temperatureK / ReferenceTemperatureK, 3.0 / 2.0) * (ReferenceTemperatureK + SutherlandConstant);
            var denominator = temperatureK + SutherlandConstant;
            var viscosity = numerator / denominator;
            return double.IsFinite(viscosity) ? Math.Max(viscosity, 1e-6) : 1.8e-5;
        }
    }
}
