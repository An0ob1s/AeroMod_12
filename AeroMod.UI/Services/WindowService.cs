
using System;
using System.Windows;

namespace AeroMod.UI.Services
{
    /// <summary>Простейший сервис открытия окон.</summary>
    public interface IWindowService
    {
        void Show2D();
        void Show3D();
    }

    public class WindowService : IWindowService
    {
        public void Show2D()
        {
            var w = new Windows.Graph2DWindow();
            w.Owner = Application.Current.MainWindow;
            w.Show();
        }

        public void Show3D()
        {
            var w = new Windows.Graph3DWindow();
            w.Owner = Application.Current.MainWindow;
            w.Show();
        }
    }
}
