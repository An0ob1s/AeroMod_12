using System.Collections.Generic;

namespace AeroMod.Domain.Services
{
    /// <summary>
    /// Результаты газового расчёта.
    /// </summary>
    public class GasResult
    {
        /// <summary>Флаг успешного выполнения расчёта</summary>
        public bool Success { get; set; }

        /// <summary>Сообщение об ошибке или диагностическая информация</summary>
        public string? Message { get; set; }

        /// <summary>Метан, % по ветвям (ключ = Branch.Id)</summary>
        public Dictionary<int, double> MethanePercent { get; } = new();

        /// <summary>Кислород, % по ветвям (ключ = Branch.Id)</summary>
        public Dictionary<int, double> OxygenPercent { get; } = new();

        /// <summary>CO₂, % по ветвям (ключ = Branch.Id)</summary>
        public Dictionary<int, double> CO2Percent { get; } = new();

        /// <summary>Сводные результаты по ветвям (для экспорта/логов)</summary>
        public List<BranchGasResult> BranchGas { get; } = new();
    }

    /// <summary>
    /// Результаты газового состава для отдельной выработки.
    /// </summary>
    public record BranchGasResult(int BranchId, double Methane, double CO2, double Oxygen);
}
