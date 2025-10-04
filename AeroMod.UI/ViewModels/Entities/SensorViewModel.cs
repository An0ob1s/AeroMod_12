using System;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using AeroMod.Domain.Entities;

namespace AeroMod.UI.ViewModels.Entities
{
    public class SensorViewModel : BaseViewModel
    {
        public Sensor Domain { get; }
        public SensorViewModel(Sensor domain)
        {
            Domain = domain;

            if (Domain.Type != SensorType.Unknown && string.IsNullOrWhiteSpace(Domain.Units))
            {
                Domain.Units = Domain.Type.GetDefaultUnits();
            }
        }

        public int Id { get => Domain.Id; set { Domain.Id = value; OnPropertyChanged(); } }
        public string Tag { get => Domain.Tag; set { Domain.Tag = value; OnPropertyChanged(); } }

        public SensorType Type
        {
            get => Domain.Type;
            set
            {
                if (Domain.Type == value)
                    return;

                Domain.Type = value;

                if (value != SensorType.Unknown)
                {
                    Domain.Units = value.GetDefaultUnits();
                    OnPropertyChanged(nameof(Units));
                }

                OnPropertyChanged();
                OnPropertyChanged(nameof(TypeName));
                OnPropertyChanged(nameof(Status));
            }
        }

        public double X
        {
            get => Domain.X;
            set { Domain.X = value; OnPropertyChanged(); }
        }

        public double Y
        {
            get => Domain.Y;
            set { Domain.Y = value; OnPropertyChanged(); }
        }

        public double Z
        {
            get => Domain.Z;
            set { Domain.Z = value; OnPropertyChanged(); }
        }

        // Для таблицы
        public string TypeName => GetDescription(Type);

        public double Value
        {
            get => Domain.Value;
            set { Domain.Value = value; OnPropertyChanged(); OnPropertyChanged(nameof(Status)); }
        }

        public string Units
        {
            get => Domain.Units;
            set { Domain.Units = value; OnPropertyChanged(); }
        }

        public double Threshold
        {
            get => Domain.Threshold;
            set { Domain.Threshold = value; OnPropertyChanged(); OnPropertyChanged(nameof(Status)); }
        }

        // Можно тоже отображать/редактировать при необходимости
        public double AlarmThreshold
        {
            get => Domain.AlarmThreshold;
            set { Domain.AlarmThreshold = value; OnPropertyChanged(); }
        }
        public int BranchId
        {
            get => Domain.BranchId;
            set { Domain.BranchId = value; OnPropertyChanged(); }
        }
        // Простейший статус по порогу: O2 — «ниже порога», остальные — «выше порога»
        public string Status => Type switch
        {
            SensorType.O2 => Value < Threshold ? "Ниже порога" : "OK",
            _ => Value > Threshold ? "Выше порога" : "OK"
        };

        private static string GetDescription(Enum value)
        {
            var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
            if (member == null)
                return value.ToString();

            var description = member.GetCustomAttribute<DescriptionAttribute>();
            return description?.Description ?? value.ToString();
        }
    }
}
