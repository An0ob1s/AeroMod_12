using System;
using System.Windows.Input;
using AeroMod.Domain.Entities;
using AeroMod.UI.Commands;

namespace AeroMod.UI.ViewModels.Editors
{
    public class PersonEditorViewModel : BaseViewModel
    {
        private readonly Person _original;

        public PersonEditorViewModel(Person person)
        {
            _original = person ?? throw new ArgumentNullException(nameof(person));
            EditablePerson = Clone(person);
            Conditions = Enum.GetValues(typeof(PersonCondition));

            SaveCommand = new RelayCommand(_ => Save());
            CancelCommand = new RelayCommand(_ => Cancel());
        }

        public Person EditablePerson { get; }

        public Array Conditions { get; }

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }

        public Action? CloseAction { get; set; }

        public Action? CancelAction { get; set; }

        private void Save()
        {
            Copy(EditablePerson, _original);
            CloseAction?.Invoke();
        }

        private void Cancel() => CancelAction?.Invoke();

        private static Person Clone(Person source)
        {
            return new Person
            {
                Id = source.Id,
                BranchId = source.BranchId,
                NodeId = source.NodeId,
                Name = source.Name,
                X = source.X,
                Y = source.Y,
                Z = source.Z,
                Speed = source.Speed,
                Condition = source.Condition,
                StrengthLevel = source.StrengthLevel,
                SelfRescuerTime = source.SelfRescuerTime,
                LampTime = source.LampTime,
                ReactionDelay = source.ReactionDelay
            };
        }

        private static void Copy(Person source, Person target)
        {
            target.BranchId = source.BranchId;
            target.NodeId = source.NodeId;
            target.Name = source.Name;
            target.X = source.X;
            target.Y = source.Y;
            target.Z = source.Z;
            target.Speed = source.Speed;
            target.Condition = source.Condition;
            target.StrengthLevel = source.StrengthLevel;
            target.SelfRescuerTime = source.SelfRescuerTime;
            target.LampTime = source.LampTime;
            target.ReactionDelay = source.ReactionDelay;
        }
    }
}
