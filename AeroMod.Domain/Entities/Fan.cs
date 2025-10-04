using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text.Json.Serialization;

namespace AeroMod.Domain.Entities
{
    /// <summary>Тип вентилятора.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FanType
    {
        [Description("Неизвестный")]
        Unknown = 0,

        [Description("Главный")]
        Main = 1,

        [Description("Вспомогательный")]
        Auxiliary = 2
    }

    public class Fan
    {
        /// <summary>Состояние вентилятора (вложенный enum для XAML: ent:Fan+FanState).</summary>
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public enum FanState
        {
            [Description("Выключен")]
            Off = 0,

            [Description("Работает")]
            On = 1,

            [Description("Авария")]
            Fault = 2,

            [Description("Обслуживание")]
            Maintenance = 3
        }

        // Идентификаторы и привязки
        public int Id { get; set; }
        /// <summary>Привязка к выработке (штреку).</summary>
        public int? BranchId { get; set; }

        // Основные сведения
        public string Name { get; set; } = string.Empty;
        /// <summary>кВт</summary>
        public double Power { get; set; }
        /// <summary>м³/с</summary>
        public double Capacity { get; set; }
        /// <summary>Па</summary>
        public double Pressure { get; set; }

        /// <summary>Состояние вентилятора (enum, сериализуется как строка).</summary>
        public FanState State { get; set; } = FanState.Off;

        /// <summary>Тип вентилятора (enum, сериализуется как строка).</summary>
        public FanType Type { get; set; } = FanType.Unknown;

        /// <summary>КПД, 0..1 (в UI показывается как %).</summary>
        public double Efficiency { get; set; }

        /// <summary>Реверсивный?</summary>
        public bool IsReversible { get; set; }

        /// <summary>Скорость вращения, об/мин.</summary>
        public double RotationSpeed { get; set; }

        /// <summary>Время пуска, с.</summary>
        public double SwitchTime { get; set; }

        /// <summary>Угол лопастей, °.</summary>
        public double BladeAngle { get; set; }

        /// <summary>Взрывозащита (класс/категория).</summary>
        public string ExplosionProofClass { get; set; } = string.Empty;

        // Координаты для 2D/3D
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }

        /// <summary>Точки характеристики ΔP(Q), м³/с — Па.</summary>
        public List<FanCurvePoint> CurvePoints { get; set; } = new();

        [JsonIgnore]
        public bool IsMainFan => Type == FanType.Main;

        [JsonIgnore]
        public bool IsLocalFan => Type == FanType.Auxiliary;
    }
}
