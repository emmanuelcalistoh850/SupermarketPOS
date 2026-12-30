using System.Windows;
using System.Windows.Controls;

namespace SupermarketPOS
{
    public partial class MainWindow : Window
    {
        public MainWindow() { InitializeComponent(); }

        private void Navigate(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null) return;
            string section = button.Content as string;
            SectionTitle.Text = section;
            SectionHeading.Text = section == "Dashboard" ? "Project foundation" : section;
            SectionDescription.Text = section == "Dashboard"
                ? "Offline desktop application shell. Modules will be connected in subsequent phases."
                : "This module is planned but is not yet operational.";
        }
    }
}
