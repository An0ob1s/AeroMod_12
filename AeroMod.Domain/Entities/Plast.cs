using System.Collections.ObjectModel;

namespace AeroMod.Domain.Entities
{
    /// <summary>
    /// Пласт
    /// </summary>
    public class Plast : ObservableEntity
    {
        public int Id { get; set; }

        private string _name = string.Empty;
        public string Name
        {
            get => _name;
            set => Set(ref _name, value);
        }
        public MethaneCategory MethaneCategory { get; set; }
        private string _coalGrade = string.Empty;
        public string CoalGrade
        {
            get => _coalGrade;
            set => Set(ref _coalGrade, value);
        }
        public bool DustExplosionRisk { get; set; }

        public ObservableCollection<Branch> Branches { get; set; } = new();
    }
}
