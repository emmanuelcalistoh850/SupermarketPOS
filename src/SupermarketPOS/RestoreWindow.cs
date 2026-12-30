using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SupermarketPOS.Persistence;
namespace SupermarketPOS
{
    internal sealed class RestoreWindow : Window
    {
        private readonly string target;
        private string source;
        private readonly TextBlock selected=new TextBlock { Text="No backup selected",TextWrapping=TextWrapping.Wrap };
        internal RestoreWindow(string target)
        {
            this.target=target;
            Title="Offline database recovery"; Width=520; Height=260; WindowStartupLocation=WindowStartupLocation.CenterScreen;
            var panel=new StackPanel { Margin=new Thickness(16) }; Content=panel;
            panel.Children.Add(new TextBlock { Text="Offline recovery",FontSize=24,FontWeight=FontWeights.Bold });
            panel.Children.Add(new TextBlock { Text="Restores the selected backup over the local database. The previous database is retained. Close all POS instances first.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8) });
            panel.Children.Add(selected);
            var choose=new Button { Content="Select backup",Margin=new Thickness(0,8,0,4) }; panel.Children.Add(choose);
            choose.Click+=(s,e)=> { var f=new OpenFileDialog { Filter="SQLite database (*.db)|*.db|All files (*.*)|*.*" }; if(f.ShowDialog(this)==true) { source=f.FileName; selected.Text=source; } };
            var restore=new Button { Content="Restore selected backup" }; panel.Children.Add(restore);
            restore.Click+=(s,e)=> {
                if(string.IsNullOrEmpty(source)) return;
                if(MessageBox.Show(this,"Replace the local database with this backup?","Confirm restore",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes) return;
                try { OfflineRestore.Restore(source,target); MessageBox.Show(this,"Restore completed. Restart the POS normally."); Close(); }
                catch(Exception ex) { MessageBox.Show(this,"Restore failed: "+ex.Message); }
            };
        }
    }
}
