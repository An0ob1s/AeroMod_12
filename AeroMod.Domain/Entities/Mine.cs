using System.Collections.ObjectModel;

namespace AeroMod.Domain.Entities
{
    /// <summary>
    /// Шахта
    /// </summary>
    public class Mine : ObservableEntity
    {
        public int Id { get; set; }

        private string _name = string.Empty;
        public string Name
        {
            get => _name;
            set => Set(ref _name, value);
        }

        private string _location = string.Empty;
        public string Location
        {
            get => _location;
            set => Set(ref _location, value);
        }

        /// <summary>Список пластов шахты</summary>
        public ObservableCollection<Plast> Plasts { get; set; } = new();
    }
}
