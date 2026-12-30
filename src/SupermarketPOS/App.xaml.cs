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
                    string testFolder = Path.Combine(Path.GetTempPath(), "SupermarketPOS-test-" + Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(testFolder);
                    try
                    {
                        var test = new PosDatabase(Path.Combine(testFolder, "test.db"));
                        test.Initialize();
                        test.Initialize();
                        using (var connection = test.Open())
                        using (var command = connection.CreateCommand())
                        {
                            command.CommandText = "PRAGMA integrity_check;";
                            if (!string.Equals(Convert.ToString(command.ExecuteScalar()), "ok", StringComparison.Ordinal))
                                throw new InvalidOperationException("SQLite integrity check failed.");
                            command.CommandText = "SELECT COUNT(*) FROM products;";
                            command.ExecuteScalar();
                        }
                        test.Backup(Path.Combine(testFolder, "backup.db"));
                    }
                    finally { Directory.Delete(testFolder, true); }
                    Shutdown(0);
                    return;
                }
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SupermarketPOS");
                var database = new PosDatabase(Path.Combine(folder, "pos.db"));
                database.Initialize();
                var window = new MainWindow();
                MainWindow = window;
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
