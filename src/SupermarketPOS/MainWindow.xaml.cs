using System.Windows;
using System.Windows.Controls;
using SupermarketPOS.Persistence;

namespace SupermarketPOS
{
    public partial class MainWindow : Window
    {
        private readonly PosDatabase database;
        private readonly Operator current;
        internal MainWindow(PosDatabase database, Operator current) { this.database = database; this.current=current; InitializeComponent(); Title="SupermarketPOS | " + current.Username; }

        private void Navigate(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null) return;
            string section = button.Content as string;
            if (section == "Expenses")
            {
                if(current.Role!="admin") { MessageBox.Show("Administrator access required."); return; }
                new ExpenseWindow(database,current.Id) { Owner=this }.ShowDialog(); return;
            }
            if (section == "Purchases")
            {
                if(current.Role!="admin") { MessageBox.Show("Administrator access required."); return; }
                new PurchaseWindow(database,current.Id) { Owner=this }.ShowDialog(); return;
            }
            if (section == "Backup")
            {
                if(current.Role!="admin") { MessageBox.Show("Administrator access required."); return; }
                new BackupWindow(database) { Owner=this }.ShowDialog(); return;
            }
            if (section == "Settings" && current.Role == "admin")
            {
                if(MessageBox.Show(this,"Open checkout rate settings? Choose No for account settings.","Settings",MessageBoxButton.YesNo)==MessageBoxResult.Yes)
                    new CheckoutSettingsWindow(database,current.Id) { Owner=this }.ShowDialog();
                else new AccountWindow(database,current.Id) { Owner=this }.ShowDialog(); return;
            }
            if (section == "Reports")
            {
                if(current.Role=="admin" && MessageBox.Show(this,"Open category inventory report? Choose No for shift reports.","Reports",MessageBoxButton.YesNo)==MessageBoxResult.Yes)
                    new CategoryReportWindow(database,current.Id) { Owner=this }.ShowDialog();
                else new ShiftWindow(database,current.Id) { Owner=this }.ShowDialog(); return;
            }
            if (section == "Cashier")
            {
                new CashierWindow(database, current.Id) { Owner = this }.ShowDialog();
                return;
            }
            if ((section == "Products" || section == "Inventory" || section == "Settings") && current.Role != "admin")
            { MessageBox.Show("Administrator access required."); return; }
            if (section == "Inventory")
            {
                new InventoryWindow(database, current.Id, current.Role) { Owner = this }.ShowDialog();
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
                ? "Select Cashier, Products, Inventory, Purchases or Reports from the navigation menu."
                : "This module is planned but is not yet operational.";
        }
    }
}
