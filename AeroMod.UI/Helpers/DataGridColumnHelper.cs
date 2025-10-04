using System.Windows;
using System.Windows.Controls;

namespace AeroMod.UI.Helpers
{
    /// <summary>
    /// Attached property для скрытия/показа колонок DataGrid.
    /// </summary>
    public static class DataGridColumnHelper
    {
        public static readonly DependencyProperty IsVisibleProperty =
            DependencyProperty.RegisterAttached(
                "IsVisible",
                typeof(bool),
                typeof(DataGridColumnHelper),
                new PropertyMetadata(true, OnIsVisibleChanged));

        public static bool GetIsVisible(DataGridColumn column) =>
            (bool)column.GetValue(IsVisibleProperty);

        public static void SetIsVisible(DataGridColumn column, bool value) =>
            column.SetValue(IsVisibleProperty, value);

        private static void OnIsVisibleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DataGridColumn col)
                col.Visibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
