
using System.Windows;
using AeroMod.Domain.Entities;
using AeroMod.UI.ViewModels;
using AeroMod.UI.ViewModels.BranchEditor;

namespace AeroMod.UI.Windows
{
    public partial class BranchEditorWindow : Window
    {
        private readonly BranchEditorViewModel _viewModel;

        public BranchEditorWindow(Branch branch, MainWindowViewModel mainVm)
        {
            InitializeComponent();
            _viewModel = new BranchEditorViewModel(branch, mainVm);
            DataContext = _viewModel;
            _viewModel.RefreshAdjacency();
            _viewModel.RefreshContents();

            _viewModel.CloseAction = () => { DialogResult = true; Close(); };
            _viewModel.CancelAction = () => { DialogResult = false; Close(); };
        }
    }
}
