using AeroMod.Domain.Entities;
using AeroMod.Domain.Services;
using AeroMod.Domain.Services.Calculation;

namespace AeroMod.Domain.Interfaces
{
    public interface INetworkSolver
    {
        NetworkResult Solve(Mine mine, SolverOptions? options = null);
    }
}
