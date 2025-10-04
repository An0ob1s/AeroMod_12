using System.Windows;
using AeroMod.UI.ViewModels.Editors;

namespace AeroMod.UI.Windows
{
    public partial class DamperEditorWindow : Window
    {
        public DamperEditorWindow(DamperEditorViewModel viewModel)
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
