using System;
using AeroMod.Domain.Entities;
using AeroMod.Domain.Interfaces;

namespace AeroMod.Domain.Services.Calculation
{
    /// <summary>
    /// Подготовка физических параметров ветви для решателя.
    /// </summary>
    public class BranchPhysicsBuilder
    {
        private readonly ILossConfigService _lossConfig;
        private readonly LeakBuilder _leakBuilder;

        public BranchPhysicsBuilder(ILossConfigService lossConfig)
        {
            _lossConfig = lossConfig ?? throw new ArgumentNullException(nameof(lossConfig));
            _leakBuilder = new LeakBuilder(_lossConfig);
        }

        public BranchPhysics Build(Branch branch, Node start, Node end, SolverOptions options)
        {
            var physics = new BranchPhysics(branch, start, end);

            var area = Math.Max(branch.CrossSectionArea, 1e-3);
            physics.Area = area;

            physics.Length = Math.Max(branch.Length, 1.0);
            var perimeter = branch.Perimeter > 0.0 ? branch.Perimeter : branch.CalculatedPerimeter;
            perimeter = Math.Max(perimeter, 1e-3);
            var hydraulicDiameter = branch.HydraulicDiameter > 0.0
                ? branch.HydraulicDiameter
                : 4.0 * area / perimeter;
            physics.HydraulicDiameter = Math.Max(hydraulicDiameter, 1e-3);
            physics.Roughness = Math.Max(branch.Roughness, 0.1) / 1000.0; // мм -> м

            var temperatureC = double.IsFinite(branch.AirTemperature) ? branch.AirTemperature : options.AmbientTemperature;
            var methane = branch.MethanePercent;
            var humidity = branch.Humidity;

            var density = options.RecalculateAirDensity
                ? AirDensity.Compute(temperatureC, methane, humidity, options.AmbientPressure)
                : options.AmbientDensity;
            physics.Density = density;
            physics.DynamicViscosity = AirViscosity.Calculate(temperatureC);

            double localCoefficient = 0.0;
            double regulatorCoefficient = 0.0;
            double zetaSum = 0.0;
            double regulatorSum = 0.0;

            if (options.EnableLocalLosses)
            {
                foreach (var damper in branch.Dampers)
                    zetaSum += _lossConfig.GetDamperZeta(damper);

                foreach (var crosscut in branch.Crosscuts)
                    zetaSum += _lossConfig.GetCrosscutZeta(crosscut);

                foreach (var obstruction in branch.Obstructions)
                    zetaSum += _lossConfig.GetObstructionZeta(obstruction);

                localCoefficient = zetaSum * density / (2.0 * area * area);

                foreach (var regulator in branch.Regulators)
                {
                    var cd = Math.Max(_lossConfig.GetRegulatorCd(regulator), 0.1);
                    var openArea = Math.Max(regulator.OpenArea * regulator.Opening, 1e-4);
                    regulatorCoefficient += density / (2.0 * cd * cd * openArea * openArea);
                    regulatorSum += 1.0 / (cd * cd * openArea * openArea);
                }
            }

            physics.LocalLossCoefficient = localCoefficient;
            physics.RegulatorCoefficient = regulatorCoefficient;
            physics.LocalLossZetaSum = zetaSum;
            physics.RegulatorSum = regulatorSum;

            double frictionFactorBase;
            if (options.UseFactResistanceIfProvided && branch.ResistanceFact > 1e-9)
            {
                var resistanceSI = branch.ResistanceFact;
                // Вычитаем локальные и регуляторные компоненты, оставшийся коэффициент считаем трением
                var mainCoeff = Math.Max(resistanceSI - (localCoefficient + regulatorCoefficient), 1e-12);
                frictionFactorBase = mainCoeff * 2.0 * physics.HydraulicDiameter * area * area / (physics.Length * density);
            }
            else if (branch.ResistanceCalc > 1e-9)
            {
                var resistanceSI = branch.ResistanceCalc;
                var mainCoeff = Math.Max(resistanceSI - (localCoefficient + regulatorCoefficient), 1e-12);
                frictionFactorBase = mainCoeff * 2.0 * physics.HydraulicDiameter * area * area / (physics.Length * density);
            }
            else
            {
                frictionFactorBase = EstimateBaseFrictionFactor(physics.Roughness / Math.Max(physics.HydraulicDiameter, 1e-6));
            }

            frictionFactorBase = Math.Clamp(frictionFactorBase, 0.005, 0.1);
            var baseFrictionCoefficient = frictionFactorBase * (physics.Length / Math.Max(physics.HydraulicDiameter, 1e-6)) * density / (2.0 * area * area);
            physics.SeriesResistance = Math.Max(baseFrictionCoefficient + localCoefficient + regulatorCoefficient, 1e-8);
            physics.BaseFrictionFactor = frictionFactorBase;
            physics.LinearResistance = 0.0;

            if (options.EnableLeaks)
                physics.LeakResistance = _leakBuilder.Build(branch, density);

            if (options.EnableNaturalVent)
                physics.NaturalPressure = NaturalVentPressure.Compute(physics.Density, options.AmbientDensity, start.Z, end.Z);

            if (options.EnableFans)
            {
                foreach (var fan in branch.Fans)
                {
                    if (fan.State != Fan.FanState.On) continue;
                    physics.Fans.Add(FanCurve.FromFan(fan));
                    if (!fan.IsReversible)
                        physics.ForwardFlowOnly = true;
                }
            }

            return physics;
        }

        private static double EstimateBaseFrictionFactor(double relativeRoughness)
        {
            relativeRoughness = Math.Clamp(relativeRoughness, 0.0, 0.05);
            return 0.02 + 0.15 * relativeRoughness;
        }
    }
}
