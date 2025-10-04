using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using AeroMod.Domain.Entities;
using AeroMod.UI.Commands;

namespace AeroMod.UI.ViewModels.Editors
{
    public class FanEditorViewModel : BaseViewModel
    {
        private readonly Fan _original;

        public FanEditorViewModel(Fan fan, ObservableCollection<Branch>? availableBranches)
        {
            _original = fan ?? throw new ArgumentNullException(nameof(fan));
            EditableFan = Clone(fan);
            FanTypes = Enum.GetValues(typeof(FanType));
            FanStates = Enum.GetValues(typeof(Fan.FanState));

            AvailableBranches = availableBranches ?? new ObservableCollection<Branch>();
            SelectedBranch = AvailableBranches.FirstOrDefault(b => b.Id == EditableFan.BranchId);

            SaveCommand = new RelayCommand(_ => Save());
            CancelCommand = new RelayCommand(_ => Cancel());
        }

        public Fan EditableFan { get; }

        public Array FanTypes { get; }

        public Array FanStates { get; }

        public ObservableCollection<Branch> AvailableBranches { get; }

        private Branch? _selectedBranch;
        public Branch? SelectedBranch
        {
            get => _selectedBranch;
            set
            {
                if (Set(ref _selectedBranch, value))
                    EditableFan.BranchId = value?.Id;
            }
        }

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }

        public Action? CloseAction { get; set; }

        public Action? CancelAction { get; set; }

        private void Save()
        {
            Copy(EditableFan, _original);
            CloseAction?.Invoke();
        }

        private void Cancel() => CancelAction?.Invoke();

        private static Fan Clone(Fan source)
        {
            return new Fan
            {
                Id = source.Id,
                BranchId = source.BranchId,
                Name = source.Name,
                Power = source.Power,
                Capacity = source.Capacity,
                Pressure = source.Pressure,
                State = source.State,
                Type = source.Type,
                Efficiency = source.Efficiency,
                IsReversible = source.IsReversible,
                RotationSpeed = source.RotationSpeed,
                SwitchTime = source.SwitchTime,
                BladeAngle = source.BladeAngle,
                ExplosionProofClass = source.ExplosionProofClass,
                X = source.X,
                Y = source.Y,
                Z = source.Z
            };
        }

        private static void Copy(Fan source, Fan target)
        {
            target.BranchId = source.BranchId;
            target.Name = source.Name;
            target.Power = source.Power;
            target.Capacity = source.Capacity;
            target.Pressure = source.Pressure;
            target.State = source.State;
            target.Type = source.Type;
            target.Efficiency = source.Efficiency;
            target.IsReversible = source.IsReversible;
            target.RotationSpeed = source.RotationSpeed;
            target.SwitchTime = source.SwitchTime;
            target.BladeAngle = source.BladeAngle;
            target.ExplosionProofClass = source.ExplosionProofClass;
            target.X = source.X;
            target.Y = source.Y;
            target.Z = source.Z;
        }
    }
}
