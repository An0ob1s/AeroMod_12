
using System.Windows;

namespace AeroMod.UI.Windows
{
    public partial class Graph2DWindow : Window
    {
        public Graph2DWindow()
        {
            InitializeComponent();
            DataContext = Application.Current.MainWindow?.DataContext;
        }

        private void Graph2DView_Loaded(object sender, RoutedEventArgs e)
        {

        }
    }
}
