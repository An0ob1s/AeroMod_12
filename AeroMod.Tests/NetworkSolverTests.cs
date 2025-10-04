using AeroMod.Domain.Entities;
using AeroMod.Domain.Infrastructure;
using AeroMod.Domain.Interfaces;
using AeroMod.Domain.Services;
using AeroMod.Domain.Services.Calculation;
using System.Linq;
using Xunit;

namespace AeroMod.Tests
{
    public class NetworkSolverTests
    {
        private static Mine CreateSimpleMine()
        {
            var mine = new Mine { Id = 1, Name = "Test" };
            var plast = new Plast { Id = 1, Name = "Пласт" };
            mine.Plasts.Add(plast);

            plast.Branches.Add(new Branch
            {
                Id = 10,
                PlastId = plast.Id,
                StartNodeId = 1,
                EndNodeId = 2,
                Length = 120,
                CrossSectionArea = 15,
                Perimeter = 18,
                ResistanceCalc = 1.5
            });

            return mine;
        }

        [Fact]
        public void Solve_WithSingleBranch_Converges()
        {
            INetworkSolver solver = new NetworkSolverWithActives(new LossConfigService());
            var mine = CreateSimpleMine();

            var result = solver.Solve(mine, new SolverOptions { MaxIterations = 50, Tolerance = 1e-3 });

            Assert.True(result.Converged);
            Assert.True(result.Iterations > 0);
            Assert.Single(result.BranchResults);
            var branch = mine.Plasts.First().Branches.First();
            Assert.Equal(branch.Id, result.BranchResults.First().BranchId);
        }

        [Fact]
        public void Solve_WithEmptyMine_ReturnsError()
        {
            INetworkSolver solver = new NetworkSolverWithActives(new LossConfigService());
            var mine = new Mine();

            var result = solver.Solve(mine);

            Assert.False(result.Converged);
            Assert.Equal("В модели отсутствуют ветви.", result.Error);
        }
    }
}
