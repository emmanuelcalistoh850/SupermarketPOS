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
                if (Array.IndexOf(e.Args, "--database-smoke-test") >= 0)
                {
                    DatabaseChecks.Run();
                    Shutdown(0);
                    return;
                }
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SupermarketPOS");
                var database = new PosDatabase(Path.Combine(folder, "pos.db"));
                database.Initialize();
                ShutdownMode = ShutdownMode.OnExplicitShutdown;
                var login = new LoginWindow(database);
                if (login.ShowDialog() != true) { Shutdown(); return; }
                var window = new MainWindow(database, login.Current);
                MainWindow = window;
                ShutdownMode = ShutdownMode.OnMainWindowClose;
                window.Show();
            }
            catch (Exception ex)
            {
                if (Array.IndexOf(e.Args, "--database-smoke-test") >= 0)
                {
                    File.WriteAllText(Path.Combine(Path.GetTempPath(), "SupermarketPOS-smoke-error.txt"), ex.ToString());
                    Shutdown(1);
                    return;
                }
                MessageBox.Show("Could not initialize the local POS database.\n" + ex.Message,
                    "SupermarketPOS", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(1);
            }
        }
    }
}
