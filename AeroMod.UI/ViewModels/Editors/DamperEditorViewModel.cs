using System;
using System.Windows.Input;
using AeroMod.Domain.Entities;
using AeroMod.UI.Commands;

namespace AeroMod.UI.ViewModels.Editors
{
    public class DamperEditorViewModel : BaseViewModel
    {
        private readonly Damper _original;

        public DamperEditorViewModel(Damper damper)
        {
            _original = damper ?? throw new ArgumentNullException(nameof(damper));
            EditableDamper = Clone(damper);
            DamperTypes = Enum.GetValues(typeof(DamperType));
            FailStates = Enum.GetValues(typeof(DamperFailState));

            SaveCommand = new RelayCommand(_ => Save());
            CancelCommand = new RelayCommand(_ => Cancel());
        }

        public Damper EditableDamper { get; }

        public Array DamperTypes { get; }

        public Array FailStates { get; }

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }

        public Action? CloseAction { get; set; }

        public Action? CancelAction { get; set; }

        private void Save()
        {
            Copy(EditableDamper, _original);
            CloseAction?.Invoke();
        }

        private void Cancel() => CancelAction?.Invoke();

        private static Damper Clone(Damper source)
        {
            return new Damper
            {
                Id = source.Id,
                BranchId = source.BranchId,
                X = source.X,
                Y = source.Y,
                Z = source.Z,
                Type = source.Type,
                Position = source.Position,
                Kv = source.Kv,
                ActuationTime = source.ActuationTime,
                FailState = source.FailState
            };
        }

        private static void Copy(Damper source, Damper target)
        {
            target.BranchId = source.BranchId;
            target.X = source.X;
            target.Y = source.Y;
            target.Z = source.Z;
            target.Type = source.Type;
            target.Position = source.Position;
            target.Kv = source.Kv;
            target.ActuationTime = source.ActuationTime;
            target.FailState = source.FailState;
        }
    }
}
