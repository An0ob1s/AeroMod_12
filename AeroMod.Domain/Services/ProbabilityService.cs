using System;
using System.Collections.Generic;
using AeroMod.Domain.Interfaces;

namespace AeroMod.Domain.Services
{
    /// <summary>
    /// Сервис расчёта надежности и вероятности отказов оборудования
    /// </summary>
    public class ProbabilityService : IProbabilityService
    {
        private readonly Random _random = new();

        /// <summary>
        /// Вероятность отказа по экспоненциальному распределению
        /// λ = 1/MTBF
        /// </summary>
        public double FailureProbabilityExponential(double time, double mtbf)
        {
            if (mtbf <= 0) return 1.0;
            double lambda = 1.0 / mtbf;
            return 1.0 - Math.Exp(-lambda * time);
        }

        /// <summary>
        /// Вероятность отказа по распределению Вейбулла
        /// shape (k) – форма, scale (η) – масштаб (характерное время)
        /// </summary>
        public double FailureProbabilityWeibull(double time, double shape, double scale)
        {
            if (shape <= 0 || scale <= 0) return 1.0;
            return 1.0 - Math.Exp(-Math.Pow(time / scale, shape));
        }

        /// <summary>
        /// Оценка надежности по Монте-Карло: вероятность того, 
        /// что элемент откажет за время T
        /// </summary>
        public double MonteCarloFailureEstimate(int simulations, double time, double mtbf)
        {
            if (simulations <= 0 || mtbf <= 0) return 1.0;

            int failures = 0;

            for (int i = 0; i < simulations; i++)
            {
                // случайное время до отказа ~ экспоненциальное распределение
                double ttf = -mtbf * Math.Log(1 - _random.NextDouble());
                if (ttf <= time)
                    failures++;
            }

            return (double)failures / simulations;
        }

        /// <summary>
        /// Среднее время до отказа (MTBF)
        /// </summary>
        public double MeanTimeBetweenFailures(List<double> timesToFailure)
        {
            if (timesToFailure == null || timesToFailure.Count == 0)
                return 0.0;

            double sum = 0;
            foreach (var t in timesToFailure)
                sum += t;

            return sum / timesToFailure.Count;
        }

        /// <summary>
        /// Среднее время восстановления (MTTR)
        /// </summary>
        public double MeanTimeToRepair(List<double> repairTimes)
        {
            if (repairTimes == null || repairTimes.Count == 0)
                return 0.0;

            double sum = 0;
            foreach (var t in repairTimes)
                sum += t;

            return sum / repairTimes.Count;
        }
    }
}
