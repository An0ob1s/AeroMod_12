using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AeroMod.Domain.Infrastructure;
using AeroMod.Domain.Services;
using AeroMod.Domain.Services.Calculation;

namespace AeroMod.UI
{
    public partial class MainWindow : Window
    {
        public MainWindow() : this(null)
        {
        }

        public MainWindow(ViewModels.MainWindowViewModel? viewModel)
        {
            InitializeComponent();
            if (viewModel != null)
            {
                DataContext = viewModel;
            }
            else if (!DesignerProperties.GetIsInDesignMode(this))
            {
                try
                {
                    DataContext = new ViewModels.MainWindowViewModel(
                        new UI.Services.SerializationService(),
                        new CalculationFacade(
                            new NetworkSolverWithActives(new LossConfigService(AppContext.BaseDirectory)),
                            new GasService()),
                        new UI.Services.DomainDataService(),
                        new Domain.Services.VisualizationService(),
                        new UI.Services.Scene3DBuilder(),
                        new Domain.Services.BranchMetricsService());
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось построить ViewModel.\n" + ex.Message,
                                    "AeroMod", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }

            
            Loaded += (_, __) => CommandManager.InvalidateRequerySuggested();
        }

        

        private void OnLogItemRightClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is ListBoxItem lbi)
            {
                lbi.IsSelected = true;
                e.Handled = false;
            }
        }

        private void CopyLogItem_Click(object sender, RoutedEventArgs e)
        {
            if (LogList?.SelectedItem is object item)
                Clipboard.SetText(item?.ToString() ?? string.Empty);
        }

        private void CopyLogSelected_Click(object sender, RoutedEventArgs e)
        {
            if (LogList?.SelectedItems?.Count > 0)
            {
                var lines = LogList.SelectedItems.Cast<object>()
                                   .Select(x => x?.ToString() ?? string.Empty);
                Clipboard.SetText(string.Join(Environment.NewLine, lines));
            }
        }

        private void CopyLogAll_Click(object sender, RoutedEventArgs e)
        {
            if (LogList?.Items?.Count > 0)
            {
                var lines = LogList.Items.Cast<object>()
                                 .Select(x => x?.ToString() ?? string.Empty);
                Clipboard.SetText(string.Join(Environment.NewLine, lines));
            }
        }

        private void ClearLog_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.MainWindowViewModel vm && vm.EventLog != null)
                vm.EventLog.Clear();
        }

        private void OnDataGridRowRightClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is DataGridRow row)
            {
                row.IsSelected = true;
            }
        }
    }
}
