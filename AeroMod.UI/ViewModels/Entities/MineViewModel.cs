using System.Collections.ObjectModel;
using AeroMod.Domain.Entities;

namespace AeroMod.UI.ViewModels.Entities
{
    public class MineViewModel : EntityViewModel<Mine>
    {
        public MineViewModel(Mine domain) : base(domain) { }

        public int Id { get => Domain.Id; set { Domain.Id = value; OnPropertyChanged(); } }
        public string Name { get => Domain.Name; set { Domain.Name = value; OnPropertyChanged(); } }
        public string Location { get => Domain.Location; set { Domain.Location = value; OnPropertyChanged(); } }

        public ObservableCollection<PlastViewModel> PlastsVm { get; } = new ObservableCollection<PlastViewModel>();

        public void SyncPlasts()
        {
            PlastsVm.Clear();
            foreach (var p in Domain.Plasts)
                PlastsVm.Add(new PlastViewModel(p));
        }
    }
}
