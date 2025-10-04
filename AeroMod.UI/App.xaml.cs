using System;
using System.Globalization;
using System.Threading;
using System.Windows;
using AeroMod.Domain.Interfaces;
using AeroMod.Domain.Infrastructure;
using AeroMod.Domain.Services;
using AeroMod.Domain.Services.Calculation;
using AeroMod.UI.Services;
using AeroMod.UI.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace AeroMod.UI
{
    /// <summary>Точка входа приложения. Русская локаль.</summary>
    public partial class App : Application
    {
        private ServiceProvider? _serviceProvider;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            var culture = new CultureInfo("ru-RU");
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
            FrameworkElement.LanguageProperty.OverrideMetadata(
                typeof(FrameworkElement),
                new FrameworkPropertyMetadata(
                    System.Windows.Markup.XmlLanguage.GetLanguage(culture.IetfLanguageTag)));

            var services = new ServiceCollection();
            ConfigureServices(services);
            _serviceProvider = services.BuildServiceProvider();

            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            MainWindow = mainWindow;
            mainWindow.Show();
        }

        private static void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton<SerializationService>();
            services.AddSingleton<DomainDataService>();
            services.AddSingleton<ILossConfigService>(_ => new LossConfigService(AppContext.BaseDirectory));
            services.AddSingleton<INetworkSolver>(sp => new NetworkSolverWithActives(sp.GetRequiredService<ILossConfigService>()));
            services.AddSingleton<IGasService, GasService>();
            services.AddSingleton<CalculationFacade>();

            services.AddSingleton<MainWindowViewModel>();
            services.AddSingleton<MainWindow>();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            base.OnExit(e);
            (_serviceProvider as IDisposable)?.Dispose();
        }
    }
}
