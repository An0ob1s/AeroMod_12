using AeroMod.Domain.Entities;
using AeroMod.Domain.Interfaces;
using System;


namespace AeroMod.Domain.Services
{
    public class SimulationService : ISimulationService
    {
        public void RunFanFailureScenario(Mine mine)
        {
            // TODO: Реализация сценария отказа вентилятора
            // Например: выключить главный вентилятор и пересчитать баланс воздуха
        }

        public void RunFloodScenario(Mine mine)
        {
            // TODO: Реализация сценария затопления
            // Например: обновить уровень воды в Sump с помощью WaterService
        }

        public void RunFireScenario(Mine mine)
        {
            // TODO: Реализация сценария пожара
            // Например: отметить ветви как задымлённые, пересчитать эвакуацию
        }
    }
}