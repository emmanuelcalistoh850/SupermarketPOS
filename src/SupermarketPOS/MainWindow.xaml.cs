using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SupermarketPOS.Persistence;

namespace SupermarketPOS
{
    public partial class MainWindow : Window
    {
        private readonly PosDatabase database;
        private readonly Operator current;
        internal MainWindow(PosDatabase database, Operator current) { this.database = database; this.current=current; InitializeComponent(); Title="Devitas Supermarket | " + current.Username; RefreshSummary(); Activated += (s,e) => RefreshSummary(); }

        private void RefreshSummary()
        {
            // Local trading day, converted to UTC to match stored timestamps.
            DateTime start=DateTime.Today, end=start.AddDays(1);
            using(var c=database.Open()) using(var cmd=c.CreateCommand())
            {
                cmd.CommandText=@"SELECT count(*),coalesce(sum(total_minor),0) FROM sales
                  WHERE created_utc >= $start AND created_utc < $end AND ($admin=1 OR user_id=$user);";
                cmd.Parameters.AddWithValue("$start",start.ToUniversalTime().ToString("o",CultureInfo.InvariantCulture));
                cmd.Parameters.AddWithValue("$end",end.ToUniversalTime().ToString("o",CultureInfo.InvariantCulture));
                cmd.Parameters.AddWithValue("$admin",current.Role=="admin"?1:0);
                cmd.Parameters.AddWithValue("$user",current.Id);
                using(var r=cmd.ExecuteReader())
                {
                    if(r.Read()) TodaySummary.Text="Today: "+r.GetInt64(0)+" sales  |  Gross sales KES "+(r.GetInt64(1)/100m).ToString("N2",CultureInfo.InvariantCulture)+"  |  "+(current.Role=="admin"?"All operators":"Your sales");
                }
            }
        }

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
            SectionHeading.Text = section == "Dashboard" ? "Store workspace" : section;
            SectionDescription.Text = section == "Dashboard"
                ? "Select a module from the navigation menu. Administrator-only modules require an administrator login."
                : "Select a module from the navigation menu.";
        }
    }
}
