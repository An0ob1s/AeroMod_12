// AeroMod.UI/ViewModels/Entities/DamperViewModel.cs
using AeroMod.Domain.Entities;

namespace AeroMod.UI.ViewModels.Entities
{
    public class DamperViewModel : BaseViewModel
    {
        public Damper Domain { get; }
        public DamperViewModel(Damper domain) => Domain = domain;

        public int Id { get => Domain.Id; set { Domain.Id = value; OnPropertyChanged(); } }
        public int BranchId { get => Domain.BranchId; set { Domain.BranchId = value; OnPropertyChanged(); } }

        public DamperType Type
        {
            get => Domain.Type;
            set { Domain.Type = value; OnPropertyChanged(); }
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

        // Алиас для совместимости с XAML (Opening <-> Position)
        public double Opening
        {
            get => Domain.Position;
            set { Domain.Position = value; OnPropertyChanged(); OnPropertyChanged(nameof(Position)); }
        }

        public double Position
        {
            get => Domain.Position;
            set { Domain.Position = value; OnPropertyChanged(); OnPropertyChanged(nameof(Opening)); }
        }

        public double Kv { get => Domain.Kv; set { Domain.Kv = value; OnPropertyChanged(); } }
        public double ActuationTime { get => Domain.ActuationTime; set { Domain.ActuationTime = value; OnPropertyChanged(); } }
        public DamperFailState FailState
        {
            get => Domain.FailState;
            set
            {
                if (Domain.FailState != value)
                {
                    Domain.FailState = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(State));
                }
            }
        }

        public DamperFailState State
        {
            get => Domain.FailState;
            set
            {
                if (Domain.FailState != value)
                {
                    Domain.FailState = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(FailState));
                }
            }
        }
    }
}
