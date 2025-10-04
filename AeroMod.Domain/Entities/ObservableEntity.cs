using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AeroMod.Domain.Entities
{
    /// <summary>
    /// Базовый класс с INotifyPropertyChanged для доменных сущностей.
    /// </summary>
    public abstract class ObservableEntity : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        protected bool Set<T>(ref T storage, T value, [CallerMemberName] string? name = null)
        {
            if (Equals(storage, value)) return false;
            storage = value;
            OnPropertyChanged(name);
            return true;
        }
    }

}
