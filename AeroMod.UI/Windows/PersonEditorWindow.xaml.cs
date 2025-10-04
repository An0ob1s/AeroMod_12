using System.Windows;
using AeroMod.UI.ViewModels.Editors;

namespace AeroMod.UI.Windows
{
    public partial class PersonEditorWindow : Window
    {
        public PersonEditorWindow(PersonEditorViewModel viewModel)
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
