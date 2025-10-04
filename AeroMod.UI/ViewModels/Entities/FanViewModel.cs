using System;
using AeroMod.Domain.Entities;

namespace AeroMod.UI.ViewModels.Entities
{
    public class FanViewModel : BaseViewModel
    {
        public Fan Domain { get; }

        public FanViewModel(Fan domain) => Domain = domain;

        // ---- Идентификаторы / связи ----
        public int Id
        {
            get => Domain.Id;
            set { if (Domain.Id != value) { Domain.Id = value; OnPropertyChanged(); } }
        }

        /// <summary>Привязка к выработке (штреку)</summary>
        public int? BranchId
        {
            get => Domain.BranchId;
            set { if (Domain.BranchId != value) { Domain.BranchId = value; OnPropertyChanged(); } }
        }

        // ---- Основные поля ----
        public string Name
        {
            get => Domain.Name;
            set { if (Domain.Name != value) { Domain.Name = value; OnPropertyChanged(); } }
        }

        /// <summary>кВт</summary>
        public double Power
        {
            get => Domain.Power;
            set { if (!value.Equals(Domain.Power)) { Domain.Power = value; OnPropertyChanged(); } }
        }

        /// <summary>м³/с</summary>
        public double Capacity
        {
            get => Domain.Capacity;
            set { if (!value.Equals(Domain.Capacity)) { Domain.Capacity = value; OnPropertyChanged(); } }
        }

        /// <summary>Па</summary>
        public double Pressure
        {
            get => Domain.Pressure;
            set { if (!value.Equals(Domain.Pressure)) { Domain.Pressure = value; OnPropertyChanged(); } }
        }

        /// <summary>КПД 0..1 (в XAML у вас стоит PercentFlex — можно продолжать его использовать)</summary>
        public double Efficiency
        {
            get => Domain.Efficiency;
            set
            {
                if (!value.Equals(Domain.Efficiency))
                {
                    Domain.Efficiency = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(EfficiencyPercent));
                }
            }
        }

        /// <summary>Альтернатива для редактирования без конвертера: 0..100 %</summary>
        public double EfficiencyPercent
        {
            get => Domain.Efficiency * 100.0;
            set
            {
                var v = Math.Clamp(value / 100.0, 0.0, 1.0);
                if (!v.Equals(Domain.Efficiency))
                {
                    Domain.Efficiency = v;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(Efficiency));
                }
            }
        }

        public bool IsReversible
        {
            get => Domain.IsReversible;
            set { if (Domain.IsReversible != value) { Domain.IsReversible = value; OnPropertyChanged(); } }
        }

        /// <summary>об/мин</summary>
        public double RotationSpeed
        {
            get => Domain.RotationSpeed;
            set { if (!value.Equals(Domain.RotationSpeed)) { Domain.RotationSpeed = value; OnPropertyChanged(); } }
        }

        /// <summary>с</summary>
        public double SwitchTime
        {
            get => Domain.SwitchTime;
            set { if (!value.Equals(Domain.SwitchTime)) { Domain.SwitchTime = value; OnPropertyChanged(); } }
        }

        /// <summary>°</summary>
        public double BladeAngle
        {
            get => Domain.BladeAngle;
            set { if (!value.Equals(Domain.BladeAngle)) { Domain.BladeAngle = value; OnPropertyChanged(); } }
        }

        public string ExplosionProofClass
        {
            get => Domain.ExplosionProofClass;
            set { if (Domain.ExplosionProofClass != value) { Domain.ExplosionProofClass = value; OnPropertyChanged(); } }
        }

        // ---- Перечисления ----
        public Fan.FanState State
        {
            get => Domain.State;
            set { if (Domain.State != value) { Domain.State = value; OnPropertyChanged(); } }
        }

        public FanType Type
        {
            get => Domain.Type;
            set { if (Domain.Type != value) { Domain.Type = value; OnPropertyChanged(); } }
        }

        // ---- Координаты ----
        public double X
        {
            get => Domain.X;
            set { if (!value.Equals(Domain.X)) { Domain.X = value; OnPropertyChanged(); } }
        }

        public double Y
        {
            get => Domain.Y;
            set { if (!value.Equals(Domain.Y)) { Domain.Y = value; OnPropertyChanged(); } }
        }

        public double Z
        {
            get => Domain.Z;
            set { if (!value.Equals(Domain.Z)) { Domain.Z = value; OnPropertyChanged(); } }
        }
    }
}
