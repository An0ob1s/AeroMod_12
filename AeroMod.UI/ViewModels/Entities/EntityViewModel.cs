using System.ComponentModel;
using AeroMod.Domain.Entities;

namespace AeroMod.UI.ViewModels.Entities
{
    public abstract class EntityViewModel<TDomain> : BaseViewModel
    {
        public TDomain Domain { get; }

        protected EntityViewModel(TDomain domain)
        {
            Domain = domain;
            if (domain is INotifyPropertyChanged npc)
            {
                npc.PropertyChanged += (s, e) =>
                {
                    // ѕроброс событий наверх Ч DataGrid перерисует нужные €чейки
                    if (!string.IsNullOrEmpty(e.PropertyName))
                        OnPropertyChanged(e.PropertyName);
                    else
                        OnPropertyChanged(null);
                };
            }
        }
    }
}
