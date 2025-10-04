using AeroMod.Domain.Entities;

namespace AeroMod.Domain.Interfaces
{
    /// <summary>
    /// Сервис пересчёта производных параметров выработки.
    /// </summary>
    public interface IBranchMetricsService
    {
        void Recalculate(Branch branch, Node? startNode, Node? endNode);
    }
}
