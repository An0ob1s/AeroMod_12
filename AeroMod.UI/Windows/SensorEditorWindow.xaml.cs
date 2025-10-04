using System.Windows;
using AeroMod.UI.ViewModels.Editors;

namespace AeroMod.UI.Windows
{
    public partial class SensorEditorWindow : Window
    {
        public SensorEditorWindow(SensorEditorViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;

            viewModel.CloseAction = () =>
            {
                DialogResult = true;
                Close();
            };

            viewModel.CancelAction = () =>
            {
                DialogResult = false;
                Close();
            };
        }
    }
}
