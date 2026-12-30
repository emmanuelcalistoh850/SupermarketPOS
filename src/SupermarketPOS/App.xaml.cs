using System;
using System.IO;
using System.Windows;
using SupermarketPOS.Persistence;

namespace SupermarketPOS
{
    public partial class App : Application
    {
        private System.Threading.Mutex instanceMutex;
        private void OnExit(object sender, ExitEventArgs e)
        {
            if(instanceMutex!=null) { instanceMutex.ReleaseMutex(); instanceMutex.Dispose(); instanceMutex=null; }
        }
        private void OnStartup(object sender, StartupEventArgs e)
        {
            try
            {
                if (Array.IndexOf(e.Args, "--extended-load-test") >= 0)
                {
                    ExtendedLoadSimulation.Run();
                    Shutdown(0);
                    return;
                }
                if (Array.IndexOf(e.Args, "--database-smoke-test") >= 0)
                {
                    DatabaseChecks.Run();
                    Shutdown(0);
                    return;
                }
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SupermarketPOS");
                bool created;
                var mutex=new System.Threading.Mutex(true,@"Local\SupermarketPOS-Database",out created);
                if(!created)
                {
                    mutex.Dispose();
                    MessageBox.Show("Another POS or recovery instance is running.");
                    Shutdown(1); return;
                }
                instanceMutex=mutex;
                Exit+=OnExit;
                string databasePath=Path.Combine(folder,"pos.db");
                if(Array.IndexOf(e.Args,"--restore-backup")>=0)
                {
                    ShutdownMode=ShutdownMode.OnExplicitShutdown;
                    new RestoreWindow(databasePath).ShowDialog();
                    Shutdown(); return;
                }
                var database = new PosDatabase(databasePath);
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
                if (Array.IndexOf(e.Args, "--database-smoke-test") >= 0 || Array.IndexOf(e.Args, "--extended-load-test") >= 0)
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
