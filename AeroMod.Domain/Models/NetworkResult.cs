// AeroMod.Domain/Services/NetworkResult.cs
using System.Collections.Generic;

namespace AeroMod.Domain.Services
{
    /// <summary>
    /// Результаты расчёта вентиляционной сети.
    /// </summary>
    public class NetworkResult
    {
        /// <summary>Флаг успешной сходимости</summary>
        public bool Converged { get; set; }

        /// <summary>Количество итераций</summary>
        public int Iterations { get; set; }

        /// <summary>Максимальная невязка по узлам</summary>
        public double MaxNodeResidual { get; set; }

        /// <summary>Результаты по ветвям (сводка)</summary>
        public List<BranchCalcResult> BranchResults { get; set; } = new();

        /// <summary>Давления в узлах (Па), ключ = Node.Id</summary>
        public Dictionary<int, double> NodePressurePa { get; set; } = new();

        /// <summary>Расходы воздуха по ветвям (м³/с), ключ = Branch.Id</summary>
        public Dictionary<int, double> BranchFlowM3S { get; set; } = new();

        /// <summary>Скорости воздуха по ветвям (м/с), ключ = Branch.Id</summary>
        public Dictionary<int, double> BranchVelocityMs { get; set; } = new();

        /// <summary>Перепады давления по ветвям (Па), ключ = Branch.Id</summary>
        public Dictionary<int, double> BranchDeltaPPa { get; set; } = new();

        // ===== Диагностика несходимости =====

        /// <summary>Короткое описание ошибки (например, "Превышено число итераций").</summary>
        public string? Error { get; set; }

        /// <summary>Подробные причины/подсказки, почему не сошлось.</summary>
        public List<string> Reasons { get; set; } = new();

        /// <summary>Топ узлов с наибольшей невязкой (для подсветки/журнала).</summary>
        public List<HotNodeResidual> HotNodes { get; set; } = new();

        /// <summary>Путь к файлу подробного лога (.logaeromod), если он был сформирован.</summary>
        public string? LogFilePath { get; set; }
    }

    /// <summary>
    /// Результаты по конкретной выработке.
    /// </summary>
    public record BranchCalcResult(
        int BranchId,
        double QCalc,
        double Velocity,
        double Depression,
        double Resistance,
        bool IsReverseFlow
    );

    /// <summary>Строка «горячий узел» с величиной невязки (м³/с).</summary>
    public record HotNodeResidual(int NodeId, double Residual);
}
