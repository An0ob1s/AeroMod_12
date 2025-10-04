
using System;
using System.Windows;
using AeroMod.Domain.Services;
using AeroMod.UI.Services;
using AeroMod.UI.ViewModels;

namespace AeroMod.UI.Windows
{
    public partial class Graph3DWindow : Window
    {
        private readonly Graph3DViewModel _viewModel;

        public Graph3DWindow()
            : this(CreateViewModelFromContext())
        {
        }

        public Graph3DWindow(Graph3DViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
            Loaded += (_, _) => _viewModel.ResetCamera();
            Closed += (_, _) => _viewModel.Dispose();
        }

        private void ResetCamera_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.ResetCamera();
        }

        private static Graph3DViewModel CreateViewModelFromContext()
        {
            if (Application.Current?.MainWindow?.DataContext is MainWindowViewModel mainVm)
            {
                return new Graph3DViewModel(mainVm, new VisualizationService(), new Scene3DBuilder());
            }

            throw new InvalidOperationException("Graph3DViewModel requires MainWindowViewModel context.");
        }
    }
}
