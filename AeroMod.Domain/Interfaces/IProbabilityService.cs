using System.Collections.Generic;

namespace AeroMod.Domain.Interfaces
{
    public interface IProbabilityService
    {
        double FailureProbabilityExponential(double time, double mtbf);
        double FailureProbabilityWeibull(double time, double shape, double scale);
        double MonteCarloFailureEstimate(int simulations, double time, double mtbf);
        double MeanTimeBetweenFailures(List<double> timesToFailure);
        double MeanTimeToRepair(List<double> repairTimes);
    }
}
