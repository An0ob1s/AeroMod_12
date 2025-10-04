using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AeroMod.Domain.Entities;
using AeroMod.Domain.Infrastructure;
using AeroMod.Domain.Interfaces;
using AeroMod.Domain.Services.Calculation;

namespace AeroMod.Domain.Services
{
    public class NetworkSolverWithActives : INetworkSolver
    {
        private readonly BranchPhysicsBuilder _physicsBuilder;

        public NetworkSolverWithActives(ILossConfigService lossConfig)
        {
            _physicsBuilder = new BranchPhysicsBuilder(lossConfig);
        }

        public NetworkResult Solve(Mine mine, SolverOptions? options = null)
        {
            if (mine == null) throw new ArgumentNullException(nameof(mine));
            var opts = options ?? new SolverOptions();

            DetailedCalculationLogger? logger = null;
            try
            {
                if (opts.EnableDetailedLog)
                {
                    var logPath = string.IsNullOrWhiteSpace(opts.LogFilePath)
                        ? Path.Combine(AppContext.BaseDirectory, $"AeroMod_{DateTime.Now:yyyyMMdd_HHmmss}.logaeromod")
                        : opts.LogFilePath!;
                    logger = new DetailedCalculationLogger(logPath);
                    logger.WriteHeader(mine, opts);
                }

                var result = new NetworkResult
                {
                    Converged = false,
                    Iterations = 0,
                    MaxNodeResidual = double.PositiveInfinity
                };

                var plasts = mine.Plasts ?? new System.Collections.ObjectModel.ObservableCollection<Plast>();
                var branches = plasts
                    .SelectMany(p => p.Branches ?? new System.Collections.ObjectModel.ObservableCollection<Branch>())
                    .ToList();

                logger?.LogModelStats(plasts.Count, branches.Count);

                if (branches.Count == 0)
                {
                    result.Converged = true;
                    result.Iterations = 0;
                    result.MaxNodeResidual = 0.0;
                    result.Reasons.Add("В модели отсутствуют ветви: расчёт сети пропущен.");
                    logger?.LogFinalResult(result);
                    result.LogFilePath = logger?.FilePath;
                    return result;
                }

                var nodes = BuildNodeMapFromBranches(branches);
                int referenceNodeId = nodes.Keys.First();

                var pressures = nodes.Keys.ToDictionary(id => id, _ => 0.0);
                var totalFlows = branches.ToDictionary(b => b.Id, _ => 0.0);
                var leakFlows = branches.ToDictionary(b => b.Id, _ => 0.0);

                var physicsList = BuildPhysics(branches, nodes, opts);
                if (!physicsList.Any())
                {
                    result.Converged = true;
                    result.Iterations = 0;
                    result.MaxNodeResidual = 0.0;
                    result.Reasons.Add("Не удалось подготовить физику ветвей (пустая сеть).");
                    logger?.LogFinalResult(result);
                    result.LogFilePath = logger?.FilePath;
                    return result;
                }

                double prevResidual = double.PositiveInfinity;
                int oscillationTicks = 0;

                for (int iter = 0; iter < opts.MaxIterations; iter++)
                {
                    foreach (var physics in physicsList)
                    {
                        var branch = physics.Branch;
                        var dp = pressures[branch.StartNodeId] - pressures[branch.EndNodeId];
                        var prevFlow = totalFlows[branch.Id];
                        var solvedFlow = SolveBranchFlow(physics, dp, prevFlow);
                        totalFlows[branch.Id] = solvedFlow;
                        leakFlows[branch.Id] = physics.ComputeLeakFlow(dp);
                    }

                    var residuals = nodes.Keys.ToDictionary(id => id, _ => 0.0);
                    foreach (var physics in physicsList)
                    {
                        var id = physics.Branch.Id;
                        var q = totalFlows[id];
                        var leak = leakFlows[id];
                        residuals[physics.Branch.StartNodeId] -= (q + leak);
                        residuals[physics.Branch.EndNodeId] += q;
                    }
                    residuals[referenceNodeId] = 0.0;

                    var maxResidual = residuals.Count == 0 ? 0.0 : residuals.Values.Max(r => Math.Abs(r));
                    var iterResult = new NetworkResult { Converged = false, Iterations = iter + 1, MaxNodeResidual = maxResidual };

                    logger?.LogIterationStart(iter + 1);
                    if (logger != null)
                    {
                        foreach (var physics in physicsList)
                        {
                            var branch = physics.Branch;
                            var dp = pressures[branch.StartNodeId] - pressures[branch.EndNodeId];
                            _ = physics.EvaluateResidual(totalFlows[branch.Id], dp);
                            logger.LogBranch(iter + 1, branch, physics, physics.LastDetails, leakFlows[branch.Id], pressures[branch.StartNodeId], pressures[branch.EndNodeId]);
                        }
                        logger.LogResiduals(iter + 1, residuals, maxResidual);
                    }

                    if (maxResidual < opts.Tolerance)
                    {
                        iterResult.Converged = true;
                        logger?.LogFinalResult(iterResult);
                        iterResult.LogFilePath = logger?.FilePath;
                        return iterResult;
                    }

                    if (maxResidual > prevResidual * 1.05)
                        oscillationTicks++;
                    else
                        oscillationTicks = Math.Max(0, oscillationTicks - 1);
                    prevResidual = maxResidual;

                    var nodeConductance = nodes.Keys.ToDictionary(id => id, _ => 0.0);
                    foreach (var phys in physicsList)
                    {
                        var g = 1.0 / Math.Max(phys.EquivalentResistance, 1e-9);
                        nodeConductance[phys.Branch.StartNodeId] += g;
                        nodeConductance[phys.Branch.EndNodeId] += g;
                    }

                    foreach (var nodeId in nodes.Keys)
                    {
                        if (nodeId == referenceNodeId) continue;
                        var g = Math.Max(nodeConductance[nodeId], 1e-9);
                        pressures[nodeId] += opts.Relaxation * residuals[nodeId] / g;
                    }
                }

                var finalResult = new NetworkResult
                {
                    Converged = false,
                    Iterations = opts.MaxIterations,
                    MaxNodeResidual = double.IsPositiveInfinity(prevResidual) ? 0.0 : prevResidual,
                    Error = "Расчёт не достиг заданного допуска."
                };
                logger?.LogFinalResult(finalResult);
                finalResult.LogFilePath = logger?.FilePath;
                return finalResult;
            }
            finally
            {
                logger?.Dispose();
            }
        }

        private List<BranchPhysics> BuildPhysics(IEnumerable<Branch> branches, IReadOnlyDictionary<int, Node> nodes, SolverOptions opts)
        {
            var list = new List<BranchPhysics>();
            foreach (var branch in branches)
            {
                if (!nodes.TryGetValue(branch.StartNodeId, out var start))
                    start = new Node { Id = branch.StartNodeId };
                if (!nodes.TryGetValue(branch.EndNodeId, out var end))
                    end = new Node { Id = branch.EndNodeId };
                list.Add(_physicsBuilder.Build(branch, start, end, opts));
            }
            return list;
        }

        private static double SolveBranchFlow(BranchPhysics physics, double nodePressureDiff, double prevFlow)
        {
            var dpEffective = nodePressureDiff + physics.NaturalPressure;
            var flow = Math.Abs(prevFlow) > 1e-6 ? prevFlow : InitialGuess(dpEffective, physics.EquivalentResistance);

            if (physics.ForwardFlowOnly && flow < 0)
                flow = Math.Abs(flow);

            for (int i = 0; i < 12; i++)
            {
                var residual = physics.EvaluateResidual(flow, dpEffective);
                if (Math.Abs(residual) < 1e-4) break;

                var derivative = physics.EvaluateDerivative(flow);
                if (Math.Abs(derivative) < 1e-8)
                    derivative = derivative >= 0 ? 1e-8 : -1e-8;

                flow -= residual / derivative;

                if (physics.ForwardFlowOnly && flow < 0)
                    flow = Math.Abs(flow);
            }
            return flow;
        }

        private static double InitialGuess(double dp, double resistance)
        {
            if (Math.Abs(dp) < 1e-9) return 0.0;
            return Math.Sign(dp) * Math.Sqrt(Math.Abs(dp) / Math.Max(resistance, 1e-9));
        }

        private static Dictionary<int, Node> BuildNodeMapFromBranches(IEnumerable<Branch> branches)
        {
            var map = new Dictionary<int, Node>();
            foreach (var br in branches)
            {
                if (!map.ContainsKey(br.StartNodeId))
                    map[br.StartNodeId] = new Node { Id = br.StartNodeId };
                if (!map.ContainsKey(br.EndNodeId))
                    map[br.EndNodeId] = new Node { Id = br.EndNodeId };
            }
            return map;
        }
    }
}