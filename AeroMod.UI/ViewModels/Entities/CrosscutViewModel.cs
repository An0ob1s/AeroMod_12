using AeroMod.Domain.Entities;

namespace AeroMod.UI.ViewModels.Entities
{
    public class CrosscutViewModel : BaseViewModel
    {
        public Crosscut Domain { get; }

        public CrosscutViewModel(Crosscut domain) => Domain = domain;

        public int Id { get => Domain.Id; set { Domain.Id = value; OnPropertyChanged(); } }
        public double Thickness { get => Domain.Thickness; set { Domain.Thickness = value; OnPropertyChanged(); } }
        public string Material { get => Domain.Material; set { Domain.Material = value; OnPropertyChanged(); } }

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

        private string _name = string.Empty;
        public string Name { get => _name; set => Set(ref _name, value); }
    }
}