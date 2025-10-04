using System;
using System.Collections.Generic;
using AeroMod.Domain.Entities;

namespace AeroMod.Domain.Services.Calculation
{
    /// <summary>
    /// Сводная физика ветви для решателя.
    /// </summary>
    public class BranchPhysics
    {
        public BranchPhysics(Branch branch, Node start, Node end)
        {
            Branch = branch ?? throw new ArgumentNullException(nameof(branch));
            StartNode = start ?? throw new ArgumentNullException(nameof(start));
            EndNode = end ?? throw new ArgumentNullException(nameof(end));
        }

        public Branch Branch { get; }
        public Node StartNode { get; }
        public Node EndNode { get; }

        /// <summary>Длина ветви, м.</summary>
        public double Length { get; set; }

        /// <summary>Гидравлический диаметр, м.</summary>
        public double HydraulicDiameter { get; set; }

        /// <summary>Эквивалентная шероховатость, м.</summary>
        public double Roughness { get; set; }

        /// <summary>Плотность воздуха, кг/м³.</summary>
        public double Density { get; set; } = 1.2;

        /// <summary>Динамическая вязкость, Па·с.</summary>
        public double DynamicViscosity { get; set; } = 1.8e-5;

        /// <summary>Суммарный коэффициент потерь для местных сопротивлений, Па·(м³/с)^-2.</summary>
        public double LocalLossCoefficient { get; set; }

        /// <summary>Суммарный коэффициент для регуляторов (оріфисов), Па·(м³/с)^-2.</summary>
        public double RegulatorCoefficient { get; set; }

        /// <summary>Базовое квадратичное сопротивление основного канала, Па·(м³/с)^-2.</summary>
        public double SeriesResistance { get; set; }

        /// <summary>Эквивалентное сопротивление утечек (параллельная ветвь), Па·(м³/с)^-2.</summary>
        public double LeakResistance { get; set; } = double.PositiveInfinity;

        /// <summary>Линейное сопротивление (Па·с/м³), используется для учёта возможных дополнительных эффектов.</summary>
        public double LinearResistance { get; set; }

        /// <summary>Давление естественной тяги (Па).</summary>
        public double NaturalPressure { get; set; }

        /// <summary>Площадь сечения, м².</summary>
        public double Area { get; set; } = 1.0;

        public List<FanCurve> Fans { get; } = new();

        /// <summary>Поток должен быть неотрицательным (непереворачиваемые вентиляторы).</summary>
        public bool ForwardFlowOnly { get; set; }

        public double LocalLossZetaSum { get; set; }
        public double RegulatorSum { get; set; }
        public double BaseFrictionFactor { get; set; }

        private ComputationDetails _lastDetails;
        public ComputationDetails LastDetails => _lastDetails;

        public double EquivalentResistance
        {
            get
            {
                var series = Math.Max(SeriesResistance, 1e-9);
                if (double.IsPositiveInfinity(LeakResistance))
                    return series;

                var leak = Math.Max(LeakResistance, 1e-9);
                var conductance = 1.0 / series + 1.0 / leak;
                return 1.0 / Math.Max(conductance, 1e-9);
            }
        }

        public double EvaluateFanDeltaP(double flow)
        {
            if (Fans.Count == 0) return 0.0;
            double sum = 0.0;
            var sign = flow >= 0 ? 1.0 : -1.0;
            var absFlow = Math.Abs(flow);
            foreach (var fan in Fans)
                sum += sign * fan.Evaluate(absFlow);
            return sum;
        }

        public double EvaluateFanDerivative(double flow)
        {
            if (Fans.Count == 0) return 0.0;
            double sum = 0.0;
            var absFlow = Math.Abs(flow);
            var sign = flow >= 0 ? 1.0 : -1.0;
            foreach (var fan in Fans)
                sum += sign * fan.EvaluateDerivative(absFlow);
            return sum;
        }

        public double SplitMainFlow(double totalFlow)
        {
            if (double.IsPositiveInfinity(LeakResistance))
                return totalFlow;

            var series = Math.Max(SeriesResistance, 1e-9);
            var leak = Math.Max(LeakResistance, 1e-9);
            var gMain = 1.0 / series;
            var gLeak = 1.0 / leak;
            var total = gMain + gLeak;
            if (total <= 0)
                return 0.0;
            return totalFlow * gMain / total;
        }

        public double EvaluateResidual(double flow, double dpEffective)
        {
            var qAbs = Math.Abs(flow);
            var frictionFactor = ComputeFrictionFactor(flow);
            var frictionCoeff = ComputeFrictionCoefficient(frictionFactor);
            var velocity = qAbs / Math.Max(Area, 1e-6);

            var friction = frictionCoeff * flow * qAbs;
            var local = LocalLossCoefficient * flow * qAbs;
            var regulator = RegulatorCoefficient * flow * qAbs;
            var fanDelta = EvaluateFanDeltaP(flow);
            var residual = friction + local + regulator + LinearResistance * flow - (dpEffective - fanDelta);

            _lastDetails = new ComputationDetails
            {
                Length = Length,
HydraulicDiameter = HydraulicDiameter,
Roughness = Roughness,
SeriesResistanceValue = SeriesResistance,
EquivalentResistanceValue = EquivalentResistance,
LinearResistanceValue = LinearResistance,
Flow = flow,
                Velocity = velocity,
                Reynolds = ComputeReynoldsNumber(velocity),
                FrictionFactor = frictionFactor,
                FrictionCoefficient = frictionCoeff,
                FrictionPressure = friction,
                LocalPressure = local,
                RegulatorPressure = regulator,
                LinearPressure = LinearResistance * flow,
                FanPressure = fanDelta,
                NaturalPressure = NaturalPressure,
                DpEffective = dpEffective,
                Residual = residual,
                Density = Density,
                Area = Area,
                LeakResistance = LeakResistance,
                LocalZetaSum = LocalLossZetaSum,
                LocalCoefficient = LocalLossCoefficient,
                RegulatorSum = RegulatorSum,
                RegulatorCoefficient = RegulatorCoefficient,
                BaseFrictionFactor = BaseFrictionFactor
            };

            return residual;
        }

        public double EvaluateDerivative(double flow)
        {
            var qAbs = Math.Abs(flow);
            var frictionFactor = ComputeFrictionFactor(flow);
            var frictionCoeff = ComputeFrictionCoefficient(frictionFactor);

            var frictionDerivative = 2.0 * frictionCoeff * qAbs;
            var localDerivative = 2.0 * LocalLossCoefficient * qAbs;
            var regulatorDerivative = 2.0 * RegulatorCoefficient * qAbs;

            return frictionDerivative + localDerivative + regulatorDerivative + LinearResistance + EvaluateFanDerivative(flow);
        }

        public double ComputeLeakFlow(double dpEffective)
        {
            if (double.IsPositiveInfinity(LeakResistance))
                return 0.0;

            if (Math.Abs(dpEffective) < 1e-9)
                return 0.0;

            var magnitude = Math.Sqrt(Math.Abs(dpEffective) / Math.Max(LeakResistance, 1e-9));
            return Math.Sign(dpEffective) * magnitude;
        }

        private double ComputeFrictionFactor(double flow)
        {
            var velocity = Math.Abs(flow) / Math.Max(Area, 1e-6);
            if (velocity < 1e-6)
                return 0.02;

            var reynolds = ComputeReynoldsNumber(velocity);

            if (reynolds < 1e-5)
                return 0.02;

            if (reynolds < 2000.0)
                return 64.0 / Math.Max(reynolds, 1.0);

            var relativeRoughness = Math.Max(Roughness, 1e-7) / Math.Max(HydraulicDiameter, 1e-6);
            var term = relativeRoughness / 3.7 + 5.74 / Math.Pow(reynolds, 0.9);
            term = Math.Max(term, 1e-9);
            var friction = 0.25 / Math.Pow(Math.Log10(term), 2);
            return double.IsFinite(friction) ? friction : 0.02;
        }

        private double ComputeFrictionCoefficient(double frictionFactor)
        {
            var lengthRatio = Length / Math.Max(HydraulicDiameter, 1e-6);
            return frictionFactor * lengthRatio * Density / (2.0 * Math.Max(Area * Area, 1e-12));
        }

        private double ComputeReynoldsNumber(double velocity) => velocity * Math.Max(HydraulicDiameter, 1e-6) * Density / Math.Max(DynamicViscosity, 1e-9);

        public readonly struct ComputationDetails
        {
            public double Flow { get; init; }
            public double Velocity { get; init; }
            public double Reynolds { get; init; }
            public double FrictionFactor { get; init; }
            public double FrictionCoefficient { get; init; }
            public double FrictionPressure { get; init; }
            public double LocalPressure { get; init; }
            public double RegulatorPressure { get; init; }
            public double LinearPressure { get; init; }
            public double FanPressure { get; init; }
            public double NaturalPressure { get; init; }
            public double DpEffective { get; init; }
            public double Residual { get; init; }
            public double Density { get; init; }
            public double Area { get; init; }
            public double LeakResistance { get; init; }
            public double LocalZetaSum { get; init; }
            public double LocalCoefficient { get; init; }
            public double RegulatorSum { get; init; }
            public double RegulatorCoefficient { get; init; }
            public double BaseFrictionFactor { get; init; }
        
            // Added for ultra-verbose logging
            public double Length { get; init; }
            public double HydraulicDiameter { get; init; }
            public double Roughness { get; init; }
            public double SeriesResistanceValue { get; init; }
            public double EquivalentResistanceValue { get; init; }
            public double LinearResistanceValue { get; init; }
        }
    }
}
