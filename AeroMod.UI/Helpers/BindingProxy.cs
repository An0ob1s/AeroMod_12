using System.Windows;

namespace AeroMod.UI.Helpers
{
    /// <summary>
    /// BindingProxy — хелпер для проброса DataContext внутрь сложных шаблонов (DataTemplate, Style).
    /// В XAML используется как невидимый объект, который держит ссылку на VM.
    /// Пример:
    /// <helpers:BindingProxy x:Key="Proxy" Data="{Binding}" />
    /// Потом в глубоком шаблоне можно сделать Binding через:
    /// {Binding Data.Branches, Source={StaticResource Proxy}}
    /// </summary>
    public class BindingProxy : Freezable
    {
        protected override Freezable CreateInstanceCore()
        {
            return new BindingProxy();
        }

        /// <summary>
        /// Основное свойство: ссылка на VM или другой объект данных.
        /// </summary>
        public object Data
        {
            get { return GetValue(DataProperty); }
            set { SetValue(DataProperty, value); }
        }

        public static readonly DependencyProperty DataProperty =
            DependencyProperty.Register("Data", typeof(object), typeof(BindingProxy), new UIPropertyMetadata(null));
    }
}
