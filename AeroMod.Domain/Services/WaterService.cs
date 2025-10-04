using System;
using System.Collections.Generic;
using AeroMod.Domain.Entities;
using AeroMod.Domain.Interfaces;

namespace AeroMod.Domain.Services
{
    /// <summary>
    /// Сервис расчёта водоотлива и затопления
    /// </summary>
    public class WaterService : IWaterService
    {
        /// <summary>
        /// Обновить уровень воды в зумпфе
        /// </summary>
        public void UpdateSumpLevel(Sump sump, List<Branch> branches, List<PumpStation> pumps, double deltaTimeHours)
        {
            if (sump == null) return;

            // Притоки из выработок
            double inflow = 0;
            foreach (var branch in branches)
            {
                inflow += branch.WaterFlow; // м³/ч
            }

            // Откачка насосами
            double pumping = 0;
            foreach (var pump in pumps)
            {
                if (IsPumpActive(pump, deltaTimeHours))
                {
                    pumping += pump.Capacity; // м³/ч
                }
            }

            // Баланс
            sump.CurrentLevel += (inflow - pumping) * deltaTimeHours;

            if (sump.CurrentLevel < 0)
                sump.CurrentLevel = 0;

            if (sump.CurrentLevel > sump.Volume)
                sump.CurrentLevel = sump.Volume; // переполнение
        }

        /// <summary>
        /// Проверить активен ли насос (учёт задержки запуска)
        /// </summary>
        private bool IsPumpActive(PumpStation pump, double deltaTimeHours)
        {
            if (pump == null) return false;

            // простая модель: насос включается после задержки
            return deltaTimeHours * 3600 >= pump.StartDelay;
        }

        /// <summary>
        /// Прогноз динамики уровня воды в зумпфе
        /// </summary>
        public List<double> ForecastWaterLevels(Sump sump, List<Branch> branches, List<PumpStation> pumps,
                                               double totalTimeHours, double stepHours)
        {
            var forecast = new List<double>();
            double currentLevel = sump.CurrentLevel;

            int steps = (int)(totalTimeHours / stepHours);

            for (int i = 0; i < steps; i++)
            {
                double inflow = 0;
                foreach (var branch in branches)
                {
                    inflow += branch.WaterFlow;
                }

                double pumping = 0;
                foreach (var pump in pumps)
                {
                    if (IsPumpActive(pump, stepHours))
                        pumping += pump.Capacity;
                }

                currentLevel += (inflow - pumping) * stepHours;

                if (currentLevel < 0) currentLevel = 0;
                if (currentLevel > sump.Volume) currentLevel = sump.Volume;

                forecast.Add(currentLevel);
            }

            return forecast;
        }
    }
}
