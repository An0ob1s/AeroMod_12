using System.Windows;
using System.Windows.Controls;

namespace AeroMod.UI
{
    public static class DataGridColumnHelper
    {
        public static bool GetIsVisible(DataGridColumn column)
        {
            return (bool)column.GetValue(IsVisibleProperty);
        }

        public static void SetIsVisible(DataGridColumn column, bool value)
        {
            column.SetValue(IsVisibleProperty, value);
        }

        public static readonly DependencyProperty IsVisibleProperty =
            DependencyProperty.RegisterAttached(
                "IsVisible",
                typeof(bool),
                typeof(DataGridColumnHelper),
                new PropertyMetadata(true, OnIsVisibleChanged));

        private static void OnIsVisibleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DataGridColumn column)
            {
                column.Visibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed;
            }
        }
    }
}
