using System;
using System.ComponentModel;

namespace AeroMod.Domain.Entities
{
    public enum DamperFailState
    {
        [Description("Неизвестно")]
        Unknown = 0,

        [Description("Открыто")]
        Open = 1,

        [Description("Закрыто")]
        Closed = 2
    }

    public class Damper
    {
        public int Id { get; set; }
        public int BranchId { get; set; }

        /// <summary>Координата X на плане, м.</summary>
        public double X { get; set; } = double.NaN;

        /// <summary>Координата Y на плане, м.</summary>
        public double Y { get; set; } = double.NaN;

        /// <summary>Координата Z (отметка), м.</summary>
        public double Z { get; set; } = double.NaN;

        /// <summary>Тип заслонки.</summary>
        public DamperType Type { get; set; } = DamperType.Unknown;

        /// <summary>Относительное открытие (0..1).</summary>
        public double Opening { get; set; } = 1.0;

        // Новые поля
        public double Position { get; set; }
        public double Kv { get; set; }
        public double ActuationTime { get; set; }
        public DamperFailState FailState { get; set; } = DamperFailState.Unknown;
    }
}
