using System;
using System;
using System.IO;
using AeroMod.Domain.Entities;
using AeroMod.Domain.Interfaces;
using AeroMod.Domain.Services.Calculation;

namespace AeroMod.Domain.Services
{
    /// <summary>
    /// Фасад для выполнения комплексных расчётов: воздух + газы.
    /// </summary>
    public class CalculationFacade
    {
        private readonly INetworkSolver _solver;
        private readonly IGasService _gas;

        public CalculationFacade(INetworkSolver solver, IGasService gas)
        {
            _solver = solver ?? throw new ArgumentNullException(nameof(solver));
            _gas = gas ?? throw new ArgumentNullException(nameof(gas));
        }

        /// <summary>
        /// Выполнить расчёт сети и распределения газов.
        /// </summary>
        /// <param name="mine">Модель шахты</param>
        /// <returns>Пара результатов (сеть, газы)</returns>
        public (NetworkResult network, GasResult gas) RunWithGas(Mine mine)
        {
            if (mine == null)
                throw new ArgumentNullException(nameof(mine));

            var logPath = Path.Combine(AppContext.BaseDirectory, $"AeroMod_{DateTime.Now:yyyyMMdd_HHmmssfff}.logaeromod");
            var network = _solver.Solve(mine, new SolverOptions
            {
                EnableDetailedLog = true,
                LogFilePath = logPath
            });
            var gas = new GasResult();

            if (network.Converged)
            {
                var gasRaw = _gas.CalculateGasDistribution(mine);
                gas.Success = true;

                foreach (var plast in mine.Plasts)
                {
                    foreach (var br in plast.Branches)
                    {
                        // Сохраняем результаты сети
                        network.BranchResults.Add(new BranchCalcResult(
                            br.Id,
                            br.QCalc,
                            br.AirVelocity,
                            br.Depression,
                            br.ResistanceCalc,
                            br.IsReverseFlow
                        ));

                        // Сохраняем результаты газового расчёта
                        if (gasRaw.MethanePercent.TryGetValue(br.Id, out double ch4))
                            br.MethanePercent = ch4;

                        if (gasRaw.CO2Percent.TryGetValue(br.Id, out double co2))
                            br.CO2Percent = co2;

                        if (gasRaw.OxygenPercent.TryGetValue(br.Id, out double o2))
                            br.OxygenPercent = o2;

                        gas.BranchGas.Add(new BranchGasResult(
                            br.Id,
                            br.MethanePercent,
                            br.CO2Percent,
                            br.OxygenPercent
                        ));
                    }
                }
            }

            return (network, gas);
        }
    }
}
