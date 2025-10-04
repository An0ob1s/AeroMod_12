using AeroMod.Domain.Entities;

namespace AeroMod.UI.ViewModels.Entities
{
    public class PersonViewModel : BaseViewModel
    {
        public Person Domain { get; }

        public PersonViewModel(Person domain) => Domain = domain;

        public int Id { get => Domain.Id; set { Domain.Id = value; OnPropertyChanged(); } }
        public double Speed { get => Domain.Speed; set { Domain.Speed = value; OnPropertyChanged(); } }
        public double StrengthLevel { get => Domain.StrengthLevel; set { Domain.StrengthLevel = value; OnPropertyChanged(); } }
        public double SelfRescuerTime { get => Domain.SelfRescuerTime; set { Domain.SelfRescuerTime = value; OnPropertyChanged(); } }
        public double LampTime { get => Domain.LampTime; set { Domain.LampTime = value; OnPropertyChanged(); } }

        public PersonCondition Condition
        {
            get => Domain.Condition;
            set { if (Domain.Condition != value) { Domain.Condition = value; OnPropertyChanged(); } }
        }

        private string _name = string.Empty;
        public string Name { get => _name; set => Set(ref _name, value); }
    }
}