using System;
using System.Threading.Tasks;
using System.Windows;
using FactureTAXI.Views;

namespace FactureTAXI
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Show Splash Screen
            var splash = new SplashWindow();
            splash.Show();

            // Simulate loading steps in a background task
            await Task.Run(async () =>
            {
                splash.SetProgress(10, "Démarrage de l'application...");
                await Task.Delay(300);

                splash.SetProgress(30, "Chargement des configurations...");
                await Task.Delay(350);

                splash.SetProgress(55, "Connexion à la base de données SQLite...");
                try
                {
                    // Triggers creation and seeding of database if needed
                    var tempDb = new Services.DbService();
                    tempDb.GetCompanyInfo();
                }
                catch (Exception ex)
                {
                    Dispatcher.Invoke(() =>
                    {
                        MessageBox.Show($"Erreur fatale d'initialisation de la base : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                    });
                }
                await Task.Delay(350);

                splash.SetProgress(75, "Chargement du catalogue et des clients...");
                await Task.Delay(350);

                splash.SetProgress(90, "Finalisation de l'interface...");
                await Task.Delay(250);

                splash.SetProgress(100, "Prêt !");
                await Task.Delay(150);
            });

            // Launch MainWindow
            var mainWindow = new MainWindow();
            
            // Set as the main application window
            App.Current.MainWindow = mainWindow;
            mainWindow.Show();

            // Close Splash Screen
            splash.Close();
        }
    }
}
