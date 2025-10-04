using AeroMod.Domain.Entities;

namespace AeroMod.UI.ViewModels.Entities
{
    public class NodeViewModel : BaseViewModel
    {
        public Node Domain { get; }

        public NodeViewModel(Node domain) => Domain = domain;

        public int Id
        {
            get => Domain.Id;
            set { Domain.Id = value; OnPropertyChanged(); }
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

        public Node.NodeType Type
        {
            get => Domain.Type;
            set { Domain.Type = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// �������� � ���� (��), ������������ � �������.
        /// </summary>
        public double Pressure
        {
            get => Domain.Pressure;
            set { Domain.Pressure = value; OnPropertyChanged(); }
        }

        public double AirVelocity
        {
            get => Domain.AirVelocity;
            set { Domain.AirVelocity = value; OnPropertyChanged(); }
        }

        public string TypeName => Domain.Type.ToString();
    }
}
