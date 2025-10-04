
using System.Windows;

namespace AeroMod.UI.Windows
{
    public partial class OpcSettingsWindow : Window
    {
        public OpcSettingsWindow()
        {
            InitializeComponent();
            Owner = Application.Current.MainWindow;
        }
    }
}
