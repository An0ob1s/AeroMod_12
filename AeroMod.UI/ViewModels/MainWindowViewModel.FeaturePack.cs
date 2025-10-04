
using System.Linq;
using System.Windows.Input;
using AeroMod.Domain.Entities;
using AeroMod.UI.Commands;

namespace AeroMod.UI.ViewModels
{
    public partial class MainWindowViewModel
    {
        public ICommand AddMineCommand => _addMine ??= new RelayCommand(_ => AddMine());
        public ICommand AddPlastCommand => _addPlast ??= new RelayCommand(AddPlast);

        private RelayCommand? _addMine, _addPlast;
        private int _mineCounter = 1;
        private int _plastCounter = 1;

        private void AddMine()
        {
            var mine = new Mine { Name = $"Шахта {_mineCounter++}" };
            Mines.Add(mine);
            SelectedMine = mine;
        }

        private void AddPlast(object? ctx)
        {
            Mine? mine = SelectedMine;
            if (ctx is Mine m) mine = m;
            if (ctx is Plast p) mine = FindMineForPlast(p) ?? SelectedMine;

            if (mine == null)
            {
                if (Mines.Count == 0)
                    AddMine();
                mine = SelectedMine ?? Mines.LastOrDefault();
            }

            if (mine != null)
            {
                var plast = new Plast { Name = $"Пласт {_plastCounter++}" };
                mine.Plasts.Add(plast);
                if (!Plasts.Contains(plast))
                    Plasts.Add(plast);
                SelectedMine = mine;
                SelectedPlast = plast;
            }
        }

        private Mine? FindMineForPlast(Plast plast)
        {
            return Mines.FirstOrDefault(x => x.Plasts.Contains(plast));
        }

        private bool TryEditHierarchyItem(object? ctx)
        {
            switch (ctx)
            {
                case Mine m:
                    var nameM = Microsoft.VisualBasic.Interaction.InputBox("Новое имя:", "Переименовать шахту", m.Name);
                    if (!string.IsNullOrWhiteSpace(nameM))
                        m.Name = nameM;
                    return true;
                case Plast p:
                    var nameP = Microsoft.VisualBasic.Interaction.InputBox("Новое имя:", "Переименовать пласт", p.Name);
                    if (!string.IsNullOrWhiteSpace(nameP))
                        p.Name = nameP;
                    return true;
                case Branch b:
                    var nameB = Microsoft.VisualBasic.Interaction.InputBox("Новое имя:", "Переименовать выработку", b.Name);
                    if (!string.IsNullOrWhiteSpace(nameB))
                        b.Name = nameB;
                    return true;
            }

            return false;
        }

        private bool TryDeleteHierarchyItem(object? ctx)
        {
            switch (ctx)
            {
                case Branch b:
                    var plast = Plasts.FirstOrDefault(x => x.Id == b.PlastId);
                    plast?.Branches.Remove(b);
                    return true;
                case Plast p:
                    var mine = FindMineForPlast(p);
                    mine?.Plasts.Remove(p);
                    Plasts.Remove(p);
                    if (SelectedPlast == p)
                        SelectedPlast = Plasts.FirstOrDefault();
                    return true;
                case Mine m:
                    Mines.Remove(m);
                    if (SelectedMine == m)
                        SelectedMine = Mines.FirstOrDefault();
                    return true;
            }

            return false;
        }

        public void EnsureDefaultMineAndPlast()
        {
            if (Mines.Count == 0)
            {
                var mine = new Mine { Name = $"Шахта {_mineCounter++}" };
                var plast = new Plast { Name = $"Пласт {_plastCounter++}" };
                mine.Plasts.Add(plast);
                Mines.Add(mine);
                if (!Plasts.Contains(plast))
                    Plasts.Add(plast);
                SelectedMine = mine;
                SelectedPlast = plast;
            }
        }
    }
}
