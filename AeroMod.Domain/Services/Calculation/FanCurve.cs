using System;
using System.Collections.Generic;
using System.Linq;
using AeroMod.Domain.Entities;

namespace AeroMod.Domain.Services.Calculation
{
    /// <summary>
    /// Аппроксимация характеристики вентилятора ΔP(Q) с линейной интерполяцией.
    /// </summary>
    public class FanCurve
    {
        private readonly List<(double Flow, double Pressure)> _points;

        private FanCurve(IEnumerable<(double Flow, double Pressure)> points)
        {
            _points = points.OrderBy(p => p.Flow).ToList();
            if (_points.Count == 0)
            {
                throw new ArgumentException("Fan curve requires at least one point", nameof(points));
            }
        }

        public static FanCurve FromFan(Fan fan)
        {
            if (fan == null) throw new ArgumentNullException(nameof(fan));

            var points = fan.CurvePoints
                .Where(p => p is { Flow: not double.NaN, Pressure: not double.NaN })
                .Select(p => (Math.Max(p.Flow, 0.0), Math.Max(p.Pressure, 0.0)))
                .ToList();

            // НОРМАЛИЗАЦИЯ ЕДИНИЦ РАСХОДА К СИ (м³/с).
            // В некоторых проектах точки кривой задавались в м³/мин или м³/ч.
            // Попытаемся сопоставить масштаб с паспортной производительностью вентилятора.
            double maxFlow = points.Count > 0 ? points.Max(p => p.Item1) : 0.0;
            double scale = 1.0; // по умолчанию считаем м³/с
            double cap = Math.Max(fan.Capacity, 0.0); // паспортная производительность, м³/с (может быть 0)

            Func<double, bool> aboutCapacity = q =>
            {
                if (cap <= 0) return false;
                // «Ожидаемый диапазон»: 0.2x..5x паспортной
                return q >= 0.2 * cap && q <= 5.0 * cap;
            };

            if (cap > 0)
            {
                // Проверяем гипотезы о единицах по близости к паспортной производительности
                if (aboutCapacity(maxFlow / 60.0))      scale = 1.0 / 60.0;      // точки были в м³/мин
                else if (aboutCapacity(maxFlow / 3600.0)) scale = 1.0 / 3600.0;  // точки были в м³/ч
                else                                      scale = 1.0;           // оставляем как есть (м³/с)
            }
            else
            {
                // Без ориентира по паспорту используем более консервативное эвристическое правило.
                if (maxFlow > 3600.0)       scale = 1.0 / 3600.0; // похоже на м³/ч
                else if (maxFlow > 500.0)   scale = 1.0 / 60.0;   // вероятно м³/мин
                else                         scale = 1.0;         // считаем м³/с
            }

            if (Math.Abs(scale - 1.0) > 1e-12)
            {
                for (int i = 0; i < points.Count; i++)
                {
                    var (q, p) = points[i];
                    points[i] = (q * scale, p);
                }
            }

            if (points.Count == 0)
            {
                // Сформируем условную линейную характеристику из паспорта вентилятора
                var capacity = Math.Max(fan.Capacity, 0.0); // м³/с
                var pressure = Math.Max(fan.Pressure, 0.0);
                points.Add((0.0, pressure));
                points.Add((Math.Max(capacity, 1.0), 0.1 * pressure));
            }

            return new FanCurve(points);
        }

        /// <summary>
        /// Перепад давления, создаваемый вентилятором при заданном расходе (м³/с).
        /// </summary>
        public double Evaluate(double flow)
        {
            if (_points.Count == 1)
                return _points[0].Pressure;

            var absFlow = Math.Abs(flow);
            if (absFlow <= _points[0].Flow)
                return _points[0].Pressure;
            if (absFlow >= _points[^1].Flow)
                return _points[^1].Pressure;

            for (var i = 1; i < _points.Count; i++)
            {
                var prev = _points[i - 1];
                var next = _points[i];
                if (absFlow <= next.Flow)
                {
                    var t = (absFlow - prev.Flow) / Math.Max(next.Flow - prev.Flow, 1e-6);
                    return prev.Pressure + (next.Pressure - prev.Pressure) * t;
                }
            }

            return 0.0;
        }

        /// <summary>
        /// Производная характеристики (Па на м³/с) для метода Ньютона.
        /// </summary>
        public double EvaluateDerivative(double flow)
        {
            var absFlow = Math.Abs(flow);
            if (_points.Count < 2)
                return 0.0;

            for (var i = 1; i < _points.Count; i++)
            {
                var prev = _points[i - 1];
                var next = _points[i];
                if (absFlow <= next.Flow)
                {
                    return (next.Pressure - prev.Pressure) / Math.Max(next.Flow - prev.Flow, 1e-6);
                }
            }

            var last = _points[^1];
            var prevLast = _points[^2];
            return (last.Pressure - prevLast.Pressure) / Math.Max(last.Flow - prevLast.Flow, 1e-6);
        }
    }
}
