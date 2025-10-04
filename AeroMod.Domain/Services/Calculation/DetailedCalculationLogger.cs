using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using AeroMod.Domain.Entities;

namespace AeroMod.Domain.Services.Calculation
{
    internal sealed class DetailedCalculationLogger : IDisposable
    {
        private readonly StringBuilder _builder = new StringBuilder();
        private readonly CultureInfo _culture = CultureInfo.InvariantCulture;
        private readonly string _filePath;
        private bool _disposed;

        public DetailedCalculationLogger(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentNullException(nameof(filePath));
            _filePath = filePath;
            var dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
        }

        public string FilePath { get { return _filePath; } }

        public void WriteHeader(Mine mine, SolverOptions options)
        {
            _builder.AppendLine("============================================================");
            _builder.AppendLine("AeroMod Ventilation Calculation Log");
            _builder.AppendLine(string.Format(_culture, "Generated: {0:u}", DateTime.Now));
            _builder.AppendLine(string.Format(_culture, "Mine: {0} (Id={1})", string.IsNullOrWhiteSpace(mine.Name) ? "(unnamed)" : mine.Name, mine.Id));
            _builder.AppendLine(string.Format(_culture, "Solver options: MaxIterations={0}, Tolerance={1}, Relaxation={2}", options.MaxIterations, options.Tolerance, options.Relaxation));
            _builder.AppendLine(string.Format(_culture, "Ambient: Temperature={0:F2} C, Pressure={1:F0} Pa", options.AmbientTemperature, options.AmbientPressure));
            _builder.AppendLine("============================================================");
            _builder.AppendLine();
        }

        public void LogModelStats(int plastsCount, int branchesCount)
        {
            _builder.AppendLine("==== Сводка модели ====");
            _builder.AppendLine(string.Format(_culture, "Plasts: {0}", plastsCount));
            _builder.AppendLine(string.Format(_culture, "Branches collected: {0}", branchesCount));
            _builder.AppendLine();
        }

        public void LogIterationStart(int iteration)
        {
            _builder.AppendLine(string.Format(_culture, "-------------------- Итерация {0} --------------------", iteration));
        }

        public void LogBranch(
            int iteration,
            Branch branch,
            BranchPhysics physics,
            BranchPhysics.ComputationDetails details,
            double leakFlow,
            double startPressure,
            double endPressure)
        {
            double flow = details.Flow;
            double absFlow = Math.Abs(flow);
            double velocity = details.Velocity;
            double area = physics.Area;

            _builder.AppendLine(string.Format(_culture, "Выработка Id={0} {1}", branch.Id, branch.Name));
            _builder.AppendLine(string.Format(_culture, "  Узлы: {0} (P={1:F2} Па) -> {2} (P={3:F2} Па)", branch.StartNodeId, startPressure, branch.EndNodeId, endPressure));
            _builder.AppendLine(string.Format(_culture, "  Q = {0:F5} м^3/с, |Q| = {1:F5} м^3/с", flow, absFlow));
            _builder.AppendLine(string.Format(_culture, "  V = Q/A = {0:F5} / {1:F4} = {2:F4} м/с", flow, area, velocity));

            // Reynolds
            double reynolds = details.Reynolds;
            _builder.AppendLine(string.Format(_culture,
                "  Reynolds = rho * v * Dh / mu = {0:F5} * {1:F4} * {2:F4} / {3} = {4:F0}",
                details.Density,
                velocity,
                physics.HydraulicDiameter,
                physics.DynamicViscosity.ToString("0.0000e+00", _culture),
                reynolds));

            // Geometry / media
            _builder.AppendLine(string.Format(_culture,
                "  Геометрия: L = {0:F2} м, A = {1:F4} м^2, Dh = {2:F4} м, k(шер.) = {3} м",
                physics.Length,
                area,
                physics.HydraulicDiameter,
                physics.Roughness.ToString("G6", _culture)));

            // Resistances
            _builder.AppendLine(string.Format(_culture,
                "  Сопротивления: R_series = {0} Па/(м^3/с)^2, R_leak = {1} Па/(м^3/с)^2, R_lin = {2} Па*с/м^3",
                physics.SeriesResistance.ToString("G6", _culture),
                physics.LeakResistance.ToString("G6", _culture),
                physics.LinearResistance.ToString("G6", _culture)));
            _builder.AppendLine(string.Format(_culture,
                "  Эквивалент: R_eq(main||leak) = {0} Па/(м^3/с)^2",
                physics.EquivalentResistance.ToString("G6", _culture)));

            // Coeffs
            _builder.AppendLine(string.Format(_culture,
                "  Коэффициенты: f = {0:F6}, zeta_sum = {1:F4}, C_loc = {2}, RegSum = {3:F4}, C_reg = {4}",
                details.FrictionFactor,
                details.LocalZetaSum,
                details.LocalCoefficient.ToString("G6", _culture),
                details.RegulatorSum,
                details.RegulatorCoefficient.ToString("G6", _culture)));

            // ΔP terms
            double qOverA = velocity;
            _builder.AppendLine(string.Format(_culture,
                "  ΔP_fric = f * (L/Dh) * (rho/2) * (Q/A)^2 = {0:F6} * ({1:F2}/{2:F4}) * ({3:F5}/2) * ({4:F4})^2 = {5:F3} Па",
                details.FrictionFactor, physics.Length, physics.HydraulicDiameter, details.Density, qOverA, details.FrictionPressure));

            if (details.LocalZetaSum > 0.0)
            {
                _builder.AppendLine(string.Format(_culture,
                    "  ΔP_loc = (Σζ * rho / 2) * (Q/A)^2 = ({0:F4} * {1:F5}/2) * ({2:F4})^2 = {3:F3} Па",
                    details.LocalZetaSum, details.Density, qOverA, details.LocalPressure));
            }
            else
            {
                _builder.AppendLine("  ΔP_loc = 0 Па (Σζ = 0)");
            }

            if (details.RegulatorPressure != 0.0)
            {
                _builder.AppendLine(string.Format(_culture,
                    "  ΔP_reg = C_reg * Q * |Q| = {0} * {1:F5} * {2:F5} = {3:F3} Па",
                    details.RegulatorCoefficient.ToString("G6", _culture), flow, absFlow, details.RegulatorPressure));
            }
            else
            {
                _builder.AppendLine("  ΔP_reg = 0 Па (регуляторы отсутствуют)");
            }

            if (Math.Abs(details.LinearPressure) > 0.0)
            {
                _builder.AppendLine(string.Format(_culture,
                    "  ΔP_lin = R_lin * Q = {0} * {1:F5} = {2:F3} Па",
                    physics.LinearResistance.ToString("G6", _culture), flow, details.LinearPressure));
            }

            if (Math.Abs(details.NaturalPressure) > 1e-6)
                _builder.AppendLine(string.Format(_culture, "  ΔP_естественная = {0:F3} Па", details.NaturalPressure));
            else
                _builder.AppendLine("  ΔP_естественная = 0 Па");

            if (Math.Abs(details.FanPressure) > 0.0)
                _builder.AppendLine(string.Format(_culture, "  ΔP_вентилятора = {0:F3} Па (сумма кривых)", details.FanPressure));
            else
                _builder.AppendLine("  ΔP_вентилятора = 0 Па");

            if (!double.IsInfinity(details.LeakResistance) && !double.IsNaN(details.LeakResistance))
                _builder.AppendLine(string.Format(_culture, "  Утечки: R_leak = {0} Па/(м^3/с)^2, Q_leak = {1:F5} м^3/с",
                    details.LeakResistance.ToString("G6", _culture), leakFlow));
            else
                _builder.AppendLine("  Утечки: отсутствуют");

            _builder.AppendLine(string.Format(_culture,
                "  Итог: ΔP_fric + ΔP_loc + ΔP_reg + ΔP_lin - (ΔP_eff - ΔP_fan) = {0:F6} Па",
                details.Residual));

            _builder.AppendLine();
        }

        public void LogResiduals(int iteration, IReadOnlyDictionary<int, double> nodeResiduals, double maxResidual)
        {
            _builder.AppendLine(string.Format(_culture, "  Невязки узлов (м^3/с), max |res| = {0:F6}", maxResidual));
            foreach (var kv in nodeResiduals.OrderByDescending(p => Math.Abs(p.Value)).Take(10))
                _builder.AppendLine(string.Format(_culture, "    Node {0}: {1:F6}", kv.Key, kv.Value));
            _builder.AppendLine();
        }

        public void LogFinalResult(NetworkResult result)
        {
            _builder.AppendLine("==================== Итог расчёта ====================");
            _builder.AppendLine(string.Format(_culture, "Converged = {0}", result.Converged));
            _builder.AppendLine(string.Format(_culture, "Iterations = {0}", result.Iterations));
            _builder.AppendLine(string.Format(_culture, "Max residual = {0:F6} м^3/с", result.MaxNodeResidual));
            if (!string.IsNullOrWhiteSpace(result.Error))
                _builder.AppendLine(string.Format(_culture, "Error: {0}", result.Error));
            if (result.Reasons.Count > 0)
            {
                _builder.AppendLine("Reasons/Notes:");
                foreach (var reason in result.Reasons)
                    _builder.AppendLine(string.Format(_culture, "  - {0}", reason));
            }
            _builder.AppendLine();
        }

        public void LogNodePressureUpdate(
            IReadOnlyDictionary<int, double> pressures,
            IReadOnlyDictionary<int, double> residuals,
            IReadOnlyDictionary<int, double> conductance,
            double relaxation,
            int referenceNodeId)
        {
            _builder.AppendLine("  Обновление давлений по узлам:");
            foreach (var id in pressures.Keys.OrderBy(id => id))
            {
                double pOld = pressures[id];
                double res = residuals.ContainsKey(id) ? residuals[id] : 0.0;
                double g = conductance.ContainsKey(id) ? conductance[id] : 0.0;
                if (id == referenceNodeId)
                {
                    _builder.AppendLine(string.Format(_culture, "    Node {0}: опорный, P = {1:F6} Па (без изменения)", id, pOld));
                    continue;
                }
                double dP = relaxation * res / Math.Max(g, 1e-9);
                double pNew = pOld + dP;
                _builder.AppendLine(string.Format(_culture, "    Node {0}: P_old={1:F6} Па, res={2:F6} м^3/с, G={3:F6} 1/(Па*с), dP={4:F6} Па, P_new={5:F6} Па",
                    id, pOld, res, g, dP, pNew));
            }
            _builder.AppendLine();
        }

        public void Flush()
        {
            if (_disposed) return;
            File.WriteAllText(_filePath, _builder.ToString(), Encoding.UTF8);
            _disposed = true;
        }

        public void Dispose()
        {
            Flush();
        }
    }
}