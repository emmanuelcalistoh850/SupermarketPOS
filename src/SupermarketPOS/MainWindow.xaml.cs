using System.Windows;
using System.Windows.Controls;
using SupermarketPOS.Persistence;

namespace SupermarketPOS
{
    public partial class MainWindow : Window
    {
        private readonly PosDatabase database;
        internal MainWindow(PosDatabase database) { this.database = database; InitializeComponent(); }

        private void Navigate(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null) return;
            string section = button.Content as string;
            if (section == "Cashier")
            {
                new CashierWindow(database) { Owner = this }.ShowDialog();
                return;
            }
            if (section == "Inventory")
            {
                new InventoryWindow(database) { Owner = this }.ShowDialog();
                return;
            }
            if (section == "Products")
            {
                new CatalogWindow(database) { Owner = this }.ShowDialog();
                return;
            }
            SectionTitle.Text = section;
            SectionHeading.Text = section == "Dashboard" ? "Project foundation" : section;
            SectionDescription.Text = section == "Dashboard"
                ? "Offline desktop application shell. Modules will be connected in subsequent phases."
                : "This module is planned but is not yet operational.";
        }
    }
}
