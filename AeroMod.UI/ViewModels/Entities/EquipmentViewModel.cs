using AeroMod.Domain.Entities;
using System;

namespace AeroMod.UI.ViewModels.Entities
{
    public class EquipmentViewModel : BaseViewModel
    {
        public Equipment Domain { get; }

        public EquipmentViewModel(Equipment domain) => Domain = domain;

        public int Id { get => Domain.Id; set { Domain.Id = value; OnPropertyChanged(); } }
        public string Name { get => Domain.Name; set { Domain.Name = value; OnPropertyChanged(); } }
        public EquipmentCategory Category { get => Domain.Category; set { Domain.Category = value; OnPropertyChanged(); } }

        public string Type => Domain.Category.ToString();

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

        public double Power
        {
            get => Domain.Parameters != null && Domain.Parameters.TryGetValue("Power", out var v) ? v : 0;
            set
            {
                Domain.Parameters ??= new System.Collections.Generic.Dictionary<string, double>();
                Domain.Parameters["Power"] = value;
                OnPropertyChanged();
            }
        }
        public int BranchId
        {
            get => Domain.BranchId;
            set { Domain.BranchId = value; OnPropertyChanged(); }
        }
        private string _state = "Норма";
        public string State { get => _state; set => Set(ref _state, value); }
    }
}