using System.Windows;
using AeroMod.UI.ViewModels.Editors;

namespace AeroMod.UI.Windows
{
    public partial class NodeEditorWindow : Window
    {
        public NodeEditorWindow(NodeEditorViewModel viewModel)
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
