using System.Collections.ObjectModel;
using AeroMod.Domain.Entities;

namespace AeroMod.UI.ViewModels.Entities
{
    public class PlastViewModel : EntityViewModel<Plast>
    {
        public PlastViewModel(Plast domain) : base(domain) => SyncBranches();

        public int Id { get => Domain.Id; set { Domain.Id = value; OnPropertyChanged(); } }
        public string Name { get => Domain.Name; set { Domain.Name = value; OnPropertyChanged(); } }
        public MethaneCategory MethaneCategory { get => Domain.MethaneCategory; set { Domain.MethaneCategory = value; OnPropertyChanged(); } }
        public string CoalGrade { get => Domain.CoalGrade; set { Domain.CoalGrade = value; OnPropertyChanged(); } }
        public bool DustExplosionRisk { get => Domain.DustExplosionRisk; set { Domain.DustExplosionRisk = value; OnPropertyChanged(); } }

        public ObservableCollection<BranchViewModel> BranchesVm { get; } = new ObservableCollection<BranchViewModel>();

        public void SyncBranches()
        {
            BranchesVm.Clear();
            foreach (var b in Domain.Branches)
                BranchesVm.Add(new BranchViewModel(b));
        }
    }
}
