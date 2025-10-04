using System;
using System.Collections.Generic;
using AeroMod.Domain.Entities;
using AeroMod.Domain.Interfaces;

namespace AeroMod.Domain.Services
{
    /// <summary>
    /// Сервис расчёта газовой обстановки: метан, CO₂, O₂.
    /// </summary>
    public class GasService : IGasService
    {
        public GasResult CalculateGasDistribution(Mine mine)
        {
            var result = new GasResult();

            if (mine == null || mine.Plasts.Count == 0)
            {
                result.Success = false;
                result.Message = "Нет данных по шахте";
                return result;
            }

            foreach (var plast in mine.Plasts)
            {
                foreach (var br in plast.Branches)
                {
                    double qAir = Math.Max(br.QCalc, 0.001); // м³/с
                    double qGas = br.GasEmission;            // м³/с

                    double ch4 = qGas / (qAir + qGas) * 100.0; // %
                    double o2 = 21.0 - ch4 * 0.2;              // условное снижение O₂
                    double co2 = ch4 * 0.05;                   // эмпирически

                    // 🔥 Записываем прямо в доменные сущности Branch
                    br.MethanePercent = Math.Round(ch4, 2);
                    br.OxygenPercent = Math.Round(o2, 2);
                    br.CO2Percent = Math.Round(co2, 2);

                    // Заполняем словари для отчёта
                    result.MethanePercent[br.Id] = br.MethanePercent;
                    result.OxygenPercent[br.Id] = br.OxygenPercent;
                    result.CO2Percent[br.Id] = br.CO2Percent;

                    // Добавляем сводку
                    result.BranchGas.Add(new BranchGasResult(
                        br.Id,
                        br.MethanePercent,
                        br.CO2Percent,
                        br.OxygenPercent
                    ));
                }
            }

            result.Success = true;
            return result;
        }

        public double ForecastGas(Plast plast)
        {
            return plast.MethaneCategory switch
            {
                MethaneCategory.I => 5.0,
                MethaneCategory.II => 10.0,
                MethaneCategory.III => 20.0,
                MethaneCategory.Сверхкатегорная => 40.0,
                _ => 0.0
            };
        }

        public double CalculateDegasification(Branch branch, IEnumerable<GasDrainBorehole> boreholes)
        {
            if (boreholes == null) return 0;
            double total = 0;
            foreach (var b in boreholes)
                total += b.FlowRate;

            return Math.Min(total, branch.GasEmission);
        }
    }
}
