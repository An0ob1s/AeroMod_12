using System;
using System.Collections.Generic;
using System.Linq;
using AeroMod.Domain.Entities;
using AeroMod.Domain.Interfaces;

namespace AeroMod.Domain.Services
{
    /// <summary>
    /// Сервис расчёта аэродинамических параметров вентиляционной сети
    /// </summary>
    public class CalculationService : ICalculationService
    {
        /// <summary>
        /// Выполняет расчёт распределения воздуха в шахте
        /// </summary>
        public void SolveAirBalance(Mine mine)
        {
            if (mine == null || mine.Plasts.Count == 0)
                throw new ArgumentException("Модель шахты пуста");

            foreach (var plast in mine.Plasts)
            {
                foreach (var branch in plast.Branches)
                {
                    // Эквивалентный диаметр
                    double deq = branch.Perimeter > 0
                        ? 4.0 * branch.CrossSectionArea / branch.Perimeter
                        : 0.0;

                    // Коэффициент трения (λ)
                    double lambda = EstimateFriction(branch.Roughness, deq);

                    // Аэродинамическое сопротивление
                    branch.ResistanceCalc = CalculateResistance(lambda, branch.Length, deq);

                    // Инициализация расхода (начальное приближение)
                    branch.QCalc = branch.QCalc > 0 ? branch.QCalc : branch.CrossSectionArea * 2.0;

                    // Начальная скорость
                    branch.AirVelocity = branch.CrossSectionArea > 0
                        ? branch.QCalc / branch.CrossSectionArea
                        : 0.0;

                    // Депрессия
                    branch.Depression = branch.ResistanceCalc * Math.Pow(branch.QCalc, 2);
                }
            }

            // Балансировка расходов в сети (итерации Харди-Кросса)
            HardyCrossIteration(mine, maxIterations: 100, tolerance: 1e-3);
        }

        /// <summary>
        /// Оценка коэффициента трения (λ) по шероховатости и диаметру
        /// (упрощённая формула, позже заменить на Колбрука–Уайта)
        /// </summary>
        private double EstimateFriction(double roughness, double deq)
        {
            if (deq <= 0) return 0.02;
            return 0.02 + 0.001 * (roughness / deq);
        }

        /// <summary>
        /// Расчёт сопротивления R
        /// </summary>
        private double CalculateResistance(double lambda, double length, double deq)
        {
            if (deq <= 0 || length <= 0) return 0.0;
            return lambda * length / deq;
        }

        /// <summary>
        /// Метод Харди-Кросса (итерационная корректировка расходов в контурах)
        /// </summary>
        private void HardyCrossIteration(Mine mine, int maxIterations, double tolerance)
        {
            for (int iter = 0; iter < maxIterations; iter++)
            {
                double maxDeltaQ = 0.0;

                foreach (var plast in mine.Plasts)
                {
                    foreach (var branch in plast.Branches)
                    {
                        // Коррекция расходов (упрощённо, пока без явного поиска контуров)
                        double deltaQ = -branch.Depression / (2 * branch.ResistanceCalc * branch.QCalc + 1e-6);
                        branch.QCalc += deltaQ;

                        // Обновление параметров
                        branch.AirVelocity = branch.CrossSectionArea > 0
                            ? branch.QCalc / branch.CrossSectionArea
                            : 0.0;
                        branch.Depression = branch.ResistanceCalc * Math.Pow(branch.QCalc, 2);

                        maxDeltaQ = Math.Max(maxDeltaQ, Math.Abs(deltaQ));
                    }
                }

                if (maxDeltaQ < tolerance)
                    break;
            }
        }
    }
}
