using System;
using System.IO;
using System.Windows;
using SupermarketPOS.Persistence;

namespace SupermarketPOS
{
    public partial class App : Application
    {
        private void OnStartup(object sender, StartupEventArgs e)
        {
            try
            {
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SupermarketPOS");
                var database = new PosDatabase(Path.Combine(folder, "pos.db"));
                database.Initialize();
                var window = new MainWindow();
                MainWindow = window;
                window.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not initialize the local POS database.\n" + ex.Message,
                    "SupermarketPOS", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(1);
            }
        }
    }
}
